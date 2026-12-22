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

import java.io.DataInputStream;
import java.io.EOFException;
import java.io.IOException;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.List;

/**
 * Collects the parts of a screen list (message 21): a start part, one part
 * per screen, an end part.
 */
public final class ImageScreenListReader {

	private static final int START_PART = 0;
	private static final int SCREEN_PART = 1;
	private static final int END_PART = 2;

	private boolean enabled = false;
	private List<ImageScreen> screens = new ArrayList<ImageScreen>();

	/**
	 * Reads one part after its command byte, always completely, so the
	 * stream stays in step even if nobody listens.
	 * @return true if this was the end part, so the list is complete
	 * @throws EOFException if the part is truncated
	 */
	public boolean readPart(InputStream stream) throws IOException {
		DataInputStream data = new DataInputStream(stream);
		int part = data.readUnsignedByte();
		int value = data.readUnsignedByte();
		if (part == START_PART) {
			enabled = value == 1;
			screens = new ArrayList<ImageScreen>();
		}
		else if (part == SCREEN_PART) {
			int width = data.readInt();
			int height = data.readInt();
			screens.add(new ImageScreen(readString(data), width, height, value));
		}
		return part == END_PART;
	}

	private static String readString(DataInputStream data) throws IOException {
		byte[] bytes = new byte[data.readUnsignedShort()];
		data.readFully(bytes);
		return new String(bytes, "UTF-8");
	}

	public boolean isEnabled() {
		return enabled;
	}

	public List<ImageScreen> getScreens() {
		return screens;
	}
}
