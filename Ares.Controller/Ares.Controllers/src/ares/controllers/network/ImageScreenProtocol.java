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

import java.io.UnsupportedEncodingException;
import java.nio.ByteBuffer;

/**
 * Encoding of the image screen commands of the controller protocol (pure; see
 * docs/IMAGE_DISPLAY.md and the golden file in Ares.Tests). Strings are a
 * 2-byte big-endian length plus UTF-8, ints 4 bytes big-endian.
 */
public final class ImageScreenProtocol {

	public static final int REQUEST_SCREENS_COMMAND = 17;
	public static final int SET_DISPLAY_COMMAND = 18;
	public static final int HIDE_IMAGES_COMMAND = 19;
	public static final int SCREENS_MESSAGE = 21;
	/** The player rejects longer device names. */
	public static final int MAX_DEVICE_NAME_BYTES = 256;

	private ImageScreenProtocol() {
	}

	/** Command 17: "I can do images, send your screens". */
	public static byte[] encodeRequestScreens() {
		return new byte[] { REQUEST_SCREENS_COMMAND };
	}

	/** Message 19: hide all images (no data). */
	public static byte[] encodeHideImages() {
		return new byte[] { HIDE_IMAGES_COMMAND };
	}

	/**
	 * Command 18 with its data, as one array.
	 * @throws IllegalArgumentException if the name has more than MAX_DEVICE_NAME_BYTES UTF-8 bytes
	 */
	public static byte[] encodeSetDisplay(boolean enabled, String deviceName) {
		byte[] name = utf8(deviceName);
		if (name.length > MAX_DEVICE_NAME_BYTES)
			throw new IllegalArgumentException("Device name too long: " + deviceName); //$NON-NLS-1$
		ByteBuffer buffer = ByteBuffer.allocate(1 + 4 + 2 + name.length);
		buffer.put((byte)SET_DISPLAY_COMMAND);
		buffer.putInt(enabled ? 1 : 0);
		buffer.putShort((short)name.length);
		buffer.put(name);
		return buffer.array();
	}

	private static byte[] utf8(String text) {
		try {
			return (text != null ? text : "").getBytes("UTF-8");
		}
		catch (UnsupportedEncodingException e) {
			throw new IllegalStateException(e); // UTF-8 is always supported
		}
	}
}
