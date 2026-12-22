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

import java.util.ArrayList;
import java.util.List;

/** The screen choice offered to the user (pure, used by the options dialog). */
public final class ImageScreenChoice {

	private ImageScreenChoice() {
	}

	/** The screens the user may choose, in the player's order. */
	private static final String DEVICE_PREFIX = "\\\\.\\"; //$NON-NLS-1$

	public static List<ImageScreen> selectableScreens(List<ImageScreen> screens) {
		List<ImageScreen> selectable = new ArrayList<ImageScreen>();
		for (ImageScreen screen : screens) {
			if (screen.isSelectable())
				selectable.add(screen);
		}
		return selectable;
	}

	/**
	 * The screen to preselect: the one the player uses, else the stored
	 * preference, else the first selectable one; null if none is selectable.
	 */
	public static ImageScreen initialChoice(List<ImageScreen> screens, String preferredDevice) {
		List<ImageScreen> selectable = selectableScreens(screens);
		if (selectable.isEmpty())
			return null;
		for (ImageScreen screen : selectable) {
			if (screen.isSelected())
				return screen;
		}
		for (ImageScreen screen : selectable) {
			if (screen.getDeviceName().equals(preferredDevice))
				return screen;
		}
		return selectable.get(0);
	}

	/** E.g. "DISPLAY2 (2560 x 1440)" for the device \\.\DISPLAY2. */
	public static String displayName(ImageScreen screen) {
		String name = screen.getDeviceName();
		if (name.startsWith(DEVICE_PREFIX))
			name = name.substring(DEVICE_PREFIX.length());
		return name + " (" + screen.getWidth() + " x " + screen.getHeight() + ")"; //$NON-NLS-1$ //$NON-NLS-2$ //$NON-NLS-3$
	}
}
