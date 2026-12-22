/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, image display implemented by Norbert Langermann

 This file is part of Ares.

 Ares is free software; you can redistribute it and/or modify
 it under the terms of the GNU General Public License as published by
 the Free Software Foundation; either version 2 of the License, or
 (at your option) any later version.

 Ares is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU General Public License for more details.

 You should have received a copy of the GNU General Public License
 along with Ares; if not, write to the Free Software
 Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
 */
package ares.controllers.network;

import java.io.BufferedReader;
import java.io.ByteArrayInputStream;
import java.io.EOFException;
import java.io.FileInputStream;
import java.io.IOException;
import java.io.InputStreamReader;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Checks the Java side of the image screen protocol against the golden byte
 * vectors shared with the C# tests (Ares.Tests/Players/ImageScreenProtocol.golden.txt).
 * Run by the ant target "test"; exits with 1 if a check fails.
 */
public final class ImageScreenProtocolCheck {

	private static int failures = 0;
	private static Map<String, byte[]> golden;

	public static void main(String[] args) throws IOException {
		if (args.length != 1) {
			System.out.println("Usage: ImageScreenProtocolCheck <golden file>");
			System.exit(2);
		}
		golden = readGoldenFile(args[0]);

		parseScreenList_ThreeScreens_MatchesGolden();
		parseScreenList_CompleteOnlyAfterEndPart();
		parseScreenList_ConsumesWholeMessage();
		parseScreenList_Empty_DisabledWithoutScreens();
		parseScreenList_SecondList_StartsFresh();
		parseScreenList_NonAsciiDeviceName_Utf8();
		parseScreenList_Truncated_Throws();
		encodeRequestScreens_IsSingleByte17();
		encodeSetDisplay_Enabled_MatchesGolden();
		encodeSetDisplay_Disabled_MatchesGolden();
		encodeSetDisplay_NonAsciiDeviceName_Utf8ByteLength();
		needsResend_SameChoice_False();
		needsResend_EnabledDiffers_True();
		needsResend_DeviceDiffers_True();
		needsResend_PreferredScreenNotAttached_True();
		needsResend_BothDisabledSameDevice_False();
		needsResend_NotFirstListOfConnection_False();
		needsResend_NoPreference_False();
		encodeSetDisplay_NameTooLong_Rejected();
		encodeSetDisplay_MaxLengthName_Accepted();
		parseScreenList_UnknownPart_IgnoredInStep();
		parseScreenList_HandedOutList_UnchangedByNextList();
		encodeHideImages_IsSingleByte19();

		if (failures > 0) {
			System.out.println(failures + " check(s) failed");
			System.exit(1);
		}
		System.out.println("All checks passed");
	}

	// --- parsing message 21 ---

	private static void parseScreenList_ThreeScreens_MatchesGolden() throws IOException {
		ImageScreenListReader reader = readWholeList(golden.get("screenList_threeScreens"));
		List<ImageScreen> screens = reader.getScreens();
		String name = "parseScreenList_ThreeScreens_MatchesGolden";
		check(name + " enabled", reader.isEnabled(), "expected enabled");
		check(name + " count", screens.size() == 3, "expected 3 screens, got " + screens.size());
		if (screens.size() != 3)
			return;
		checkScreen(name + " screen 1", screens.get(0), "\\\\.\\DISPLAY1", 1920, 1080, false, true, false);
		checkScreen(name + " screen 2", screens.get(1), "\\\\.\\DISPLAY2", 2560, 1440, true, false, true);
		checkScreen(name + " screen 3", screens.get(2), "\\\\.\\DISPLAY3", 1280, 1024, false, false, true);
	}

	private static void parseScreenList_CompleteOnlyAfterEndPart() throws IOException {
		ByteArrayInputStream stream = new ByteArrayInputStream(golden.get("screenList_threeScreens"));
		ImageScreenListReader reader = new ImageScreenListReader();
		List<Boolean> results = new ArrayList<Boolean>();
		while (stream.available() > 0) {
			stream.read(); // command byte 21, read by the connection's listen loop
			results.add(reader.readPart(stream));
		}
		check("parseScreenList_CompleteOnlyAfterEndPart",
				results.equals(Arrays.asList(false, false, false, false, true)),
				"expected [false, false, false, false, true], got " + results);
	}

	private static void parseScreenList_ConsumesWholeMessage() throws IOException {
		byte[] message = golden.get("screenList_threeScreens");
		ByteArrayInputStream stream = new ByteArrayInputStream(message);
		ImageScreenListReader reader = new ImageScreenListReader();
		int parts = 0;
		boolean complete = false;
		while (!complete && stream.available() > 0) {
			int command = stream.read();
			check("parseScreenList_ConsumesWholeMessage command byte of part " + parts, command == 21,
					"expected 21, got " + command);
			complete = reader.readPart(stream);
			++parts;
		}
		check("parseScreenList_ConsumesWholeMessage", complete && stream.available() == 0 && parts == 5,
				"complete=" + complete + ", parts=" + parts + ", bytes left=" + stream.available());
	}

	private static void parseScreenList_Empty_DisabledWithoutScreens() throws IOException {
		ImageScreenListReader reader = readWholeList(golden.get("screenList_empty"));
		check("parseScreenList_Empty_DisabledWithoutScreens", !reader.isEnabled() && reader.getScreens().isEmpty(),
				"enabled=" + reader.isEnabled() + ", screens=" + reader.getScreens().size());
	}

	private static void parseScreenList_SecondList_StartsFresh() throws IOException {
		ImageScreenListReader reader = new ImageScreenListReader();
		readParts(reader, golden.get("screenList_threeScreens"));
		readParts(reader, golden.get("screenList_empty"));
		check("parseScreenList_SecondList_StartsFresh", !reader.isEnabled() && reader.getScreens().isEmpty(),
				"enabled=" + reader.isEnabled() + ", screens=" + reader.getScreens().size());
	}

	private static void parseScreenList_NonAsciiDeviceName_Utf8() throws IOException {
		// 21 0 1, 21 1 4 + 800x600 + "Bildschirm \u00C4" (13 UTF-8 bytes), 21 2 0
		byte[] message = concat(new byte[] { 21, 0, 1, 21, 1, 4, 0, 0, 3, 32, 0, 0, 2, 88, 0, 13 },
				utf8("Bildschirm \u00C4"), new byte[] { 21, 2, 0 });
		ImageScreenListReader reader = readWholeList(message);
		String name = reader.getScreens().size() == 1 ? reader.getScreens().get(0).getDeviceName() : "<none>";
		check("parseScreenList_NonAsciiDeviceName_Utf8", "Bildschirm \u00C4".equals(name), "got " + name);
	}

	private static void parseScreenList_Truncated_Throws() throws IOException {
		byte[] message = golden.get("screenList_threeScreens");
		byte[] truncated = Arrays.copyOf(message, 20); // ends inside the first screen's device name
		boolean threw = false;
		try {
			readParts(new ImageScreenListReader(), truncated);
		}
		catch (EOFException e) {
			threw = true;
		}
		check("parseScreenList_Truncated_Throws", threw, "expected an EOFException");
	}

	// --- encoding 17 and 18 ---

	private static void encodeRequestScreens_IsSingleByte17() {
		checkBytes("encodeRequestScreens_IsSingleByte17", new byte[] { 17 }, ImageScreenProtocol.encodeRequestScreens());
	}

	private static void encodeHideImages_IsSingleByte19() {
		checkBytes("encodeHideImages_IsSingleByte19", golden.get("hideImages"), ImageScreenProtocol.encodeHideImages());
	}

	private static void encodeSetDisplay_Enabled_MatchesGolden() throws IOException {
		checkBytes("encodeSetDisplay_Enabled_MatchesGolden", golden.get("setDisplay_enabled"),
				ImageScreenProtocol.encodeSetDisplay(true, "\\\\.\\DISPLAY2"));
	}

	private static void encodeSetDisplay_Disabled_MatchesGolden() throws IOException {
		checkBytes("encodeSetDisplay_Disabled_MatchesGolden", golden.get("setDisplay_disabled"),
				ImageScreenProtocol.encodeSetDisplay(false, ""));
	}

	private static void encodeSetDisplay_NonAsciiDeviceName_Utf8ByteLength() throws IOException {
		// "Bildschirm \u00C4" is 12 characters but 13 UTF-8 bytes
		byte[] expected = concat(new byte[] { 18, 0, 0, 0, 1, 0, 13 }, utf8("Bildschirm \u00C4"));
		checkBytes("encodeSetDisplay_NonAsciiDeviceName_Utf8ByteLength", expected,
				ImageScreenProtocol.encodeSetDisplay(true, "Bildschirm \u00C4"));
	}

	// --- re-sending the Controller's choice (D11) ---

	private static List<ImageScreen> reportedScreens(String selectedDevice) {
		List<ImageScreen> screens = new ArrayList<ImageScreen>();
		screens.add(new ImageScreen("\\\\.\\DISPLAY1", 1920, 1080, ImageScreen.PRIMARY_FLAG));
		screens.add(new ImageScreen("\\\\.\\DISPLAY2", 1920, 1080,
				ImageScreen.SELECTABLE_FLAG | ("\\\\.\\DISPLAY2".equals(selectedDevice) ? ImageScreen.SELECTED_FLAG : 0)));
		screens.add(new ImageScreen("\\\\.\\DISPLAY3", 1920, 1080,
				ImageScreen.SELECTABLE_FLAG | ("\\\\.\\DISPLAY3".equals(selectedDevice) ? ImageScreen.SELECTED_FLAG : 0)));
		return screens;
	}

	private static void needsResend_SameChoice_False() {
		check("needsResend_SameChoice_False",
				!ImageScreenProtocol.needsResend(true, true, "\\\\.\\DISPLAY2", true, reportedScreens("\\\\.\\DISPLAY2")),
				"expected false");
	}

	private static void needsResend_EnabledDiffers_True() {
		check("needsResend_EnabledDiffers_True",
				ImageScreenProtocol.needsResend(true, true, "\\\\.\\DISPLAY2", false, reportedScreens("\\\\.\\DISPLAY2")),
				"expected true");
	}

	private static void needsResend_DeviceDiffers_True() {
		check("needsResend_DeviceDiffers_True",
				ImageScreenProtocol.needsResend(true, true, "\\\\.\\DISPLAY2", true, reportedScreens("\\\\.\\DISPLAY3")),
				"expected true");
	}

	private static void needsResend_PreferredScreenNotAttached_True() {
		check("needsResend_PreferredScreenNotAttached_True",
				ImageScreenProtocol.needsResend(true, true, "\\\\.\\DISPLAY9", true, reportedScreens("")),
				"expected true");
	}

	private static void needsResend_BothDisabledSameDevice_False() {
		check("needsResend_BothDisabledSameDevice_False",
				!ImageScreenProtocol.needsResend(true, false, "\\\\.\\DISPLAY3", false, reportedScreens("\\\\.\\DISPLAY3")),
				"expected false");
	}

	// D11: only after the first list of a connection, otherwise an unselectable
	// preferred screen (unplugged, primary) would bounce 18 and 21 forever
	private static void needsResend_NotFirstListOfConnection_False() {
		check("needsResend_NotFirstListOfConnection_False",
				!ImageScreenProtocol.needsResend(false, true, "\\\\.\\DISPLAY9", true, reportedScreens("")),
				"expected false");
	}

	private static void needsResend_NoPreference_False() {
		check("needsResend_NoPreference_False",
				!ImageScreenProtocol.needsResend(true, true, null, false, reportedScreens("")),
				"expected false");
	}

	// --- device name limit (the player rejects more than 256 bytes) ---

	private static void encodeSetDisplay_NameTooLong_Rejected() {
		boolean rejected = false;
		try {
			ImageScreenProtocol.encodeSetDisplay(true, repeat('x', 257));
		}
		catch (IllegalArgumentException e) {
			rejected = true;
		}
		check("encodeSetDisplay_NameTooLong_Rejected", rejected, "expected an IllegalArgumentException");
	}

	// (G)
	private static void encodeSetDisplay_MaxLengthName_Accepted() {
		byte[] encoded = null;
		try {
			encoded = ImageScreenProtocol.encodeSetDisplay(true, repeat('x', 256));
		}
		catch (IllegalArgumentException e) {
		}
		check("encodeSetDisplay_MaxLengthName_Accepted (G)", encoded != null && encoded.length == 1 + 4 + 2 + 256,
				"expected 263 bytes, got " + (encoded == null ? "an exception" : encoded.length + " bytes"));
	}

	// --- robustness of the reader (G) ---

	private static void parseScreenList_UnknownPart_IgnoredInStep() throws IOException {
		// 21 0 1, 21 3 0 (unknown part, 2 bytes after the command byte), 21 2 0
		ImageScreenListReader reader = readWholeList(new byte[] { 21, 0, 1, 21, 3, 0, 21, 2, 0 });
		check("parseScreenList_UnknownPart_IgnoredInStep (G)", reader.isEnabled() && reader.getScreens().isEmpty(),
				"enabled=" + reader.isEnabled() + ", screens=" + reader.getScreens().size());
	}

	private static void parseScreenList_HandedOutList_UnchangedByNextList() throws IOException {
		// the listener hands the list to the UI thread, so the next list must not change it
		ImageScreenListReader reader = new ImageScreenListReader();
		readParts(reader, golden.get("screenList_threeScreens"));
		List<ImageScreen> first = reader.getScreens();
		readParts(reader, golden.get("screenList_threeScreens"));
		check("parseScreenList_HandedOutList_UnchangedByNextList (G)", first.size() == 3,
				"expected 3 screens, got " + first.size());
	}

	// --- helpers ---

	private static ImageScreenListReader readWholeList(byte[] message) throws IOException {
		ImageScreenListReader reader = new ImageScreenListReader();
		readParts(reader, message);
		return reader;
	}

	private static void readParts(ImageScreenListReader reader, byte[] message) throws IOException {
		ByteArrayInputStream stream = new ByteArrayInputStream(message);
		boolean complete = false;
		while (!complete) {
			if (stream.read() < 0) // command byte 21, read by the connection's listen loop
				throw new EOFException();
			complete = reader.readPart(stream);
		}
	}

	private static void checkScreen(String name, ImageScreen screen, String deviceName, int width, int height,
			boolean selected, boolean primary, boolean selectable) {
		String actual = screen.getDeviceName() + " " + screen.getWidth() + "x" + screen.getHeight() + " selected="
				+ screen.isSelected() + " primary=" + screen.isPrimary() + " selectable=" + screen.isSelectable();
		String expected = deviceName + " " + width + "x" + height + " selected=" + selected + " primary=" + primary
				+ " selectable=" + selectable;
		check(name, expected.equals(actual), "expected " + expected + ", got " + actual);
	}

	private static void checkBytes(String name, byte[] expected, byte[] actual) {
		check(name, Arrays.equals(expected, actual), "expected " + toHex(expected) + ", got " + toHex(actual));
	}

	private static void check(String name, boolean condition, String detail) {
		if (condition) {
			System.out.println("PASS " + name);
		}
		else {
			System.out.println("FAIL " + name + ": " + detail);
			++failures;
		}
	}

	private static Map<String, byte[]> readGoldenFile(String path) throws IOException {
		Map<String, byte[]> vectors = new HashMap<String, byte[]>();
		BufferedReader reader = new BufferedReader(new InputStreamReader(new FileInputStream(path), "UTF-8"));
		try {
			String line;
			while ((line = reader.readLine()) != null) {
				line = line.trim();
				if (line.length() == 0 || line.startsWith("#"))
					continue;
				int separator = line.indexOf('=');
				vectors.put(line.substring(0, separator).trim(), fromHex(line.substring(separator + 1).trim()));
			}
		}
		finally {
			reader.close();
		}
		return vectors;
	}

	private static byte[] fromHex(String hex) {
		String[] parts = hex.split("\\s+");
		byte[] bytes = new byte[parts.length];
		for (int i = 0; i < parts.length; ++i) {
			bytes[i] = (byte)Integer.parseInt(parts[i], 16);
		}
		return bytes;
	}

	private static String toHex(byte[] bytes) {
		if (bytes == null)
			return "null";
		StringBuilder builder = new StringBuilder();
		for (byte b : bytes) {
			builder.append(String.format("%02X ", b & 0xFF));
		}
		return builder.toString().trim();
	}

	private static String repeat(char c, int count) {
		char[] chars = new char[count];
		Arrays.fill(chars, c);
		return new String(chars);
	}

	private static byte[] utf8(String text) throws IOException {
		return text.getBytes("UTF-8");
	}

	private static byte[] concat(byte[]... arrays) {
		int length = 0;
		for (byte[] array : arrays)
			length += array.length;
		byte[] result = new byte[length];
		int offset = 0;
		for (byte[] array : arrays) {
			System.arraycopy(array, 0, result, offset, array.length);
			offset += array.length;
		}
		return result;
	}
}
