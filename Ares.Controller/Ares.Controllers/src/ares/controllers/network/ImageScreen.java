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

/** A screen of the player's computer, as reported in message 21. */
public final class ImageScreen {

	public static final int SELECTED_FLAG = 1;
	public static final int PRIMARY_FLAG = 2;
	public static final int SELECTABLE_FLAG = 4;

	private final String deviceName;
	private final int width;
	private final int height;
	private final int flags;

	public ImageScreen(String deviceName, int width, int height, int flags) {
		this.deviceName = deviceName;
		this.width = width;
		this.height = height;
		this.flags = flags;
	}

	public String getDeviceName() {
		return deviceName;
	}

	public int getWidth() {
		return width;
	}

	public int getHeight() {
		return height;
	}

	/** Whether the player shows images on this screen (if image display is enabled). */
	public boolean isSelected() {
		return (flags & SELECTED_FLAG) != 0;
	}

	public boolean isPrimary() {
		return (flags & PRIMARY_FLAG) != 0;
	}

	/** Whether the player accepts this screen for images (never the primary screen). */
	public boolean isSelectable() {
		return (flags & SELECTABLE_FLAG) != 0;
	}
}
