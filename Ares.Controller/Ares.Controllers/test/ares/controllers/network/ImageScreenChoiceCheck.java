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

/**
 * Checks the screen choice shown in the Controller's options dialog.
 * Run by the ant target "test"; exits with 1 if a check fails.
 */
public final class ImageScreenChoiceCheck {

	private static int failures = 0;

	private static final String DISPLAY1 = "\\\\.\\DISPLAY1";
	private static final String DISPLAY2 = "\\\\.\\DISPLAY2";
	private static final String DISPLAY3 = "\\\\.\\DISPLAY3";

	public static void main(String[] args) {
		selectableScreens_OnlySelectableInOrder();
		initialChoice_ReportedSelected_WinsOverPreference();
		initialChoice_NoneSelected_Preferred();
		initialChoice_NoneSelectedNoPreference_First();
		initialChoice_PreferredNotSelectable_First();
		initialChoice_NoSelectableScreen_Null();
		displayName_StripsDevicePrefix();
		displayName_OtherName_Unchanged();

		if (failures > 0) {
			System.out.println(failures + " check(s) failed");
			System.exit(1);
		}
		System.out.println("All checks passed");
	}

	private static List<ImageScreen> screens(String selectedDevice) {
		List<ImageScreen> screens = new ArrayList<ImageScreen>();
		screens.add(new ImageScreen(DISPLAY1, 1920, 1080, ImageScreen.PRIMARY_FLAG));
		screens.add(new ImageScreen(DISPLAY2, 2560, 1440, ImageScreen.SELECTABLE_FLAG
				| (DISPLAY2.equals(selectedDevice) ? ImageScreen.SELECTED_FLAG : 0)));
		screens.add(new ImageScreen(DISPLAY3, 1280, 1024, ImageScreen.SELECTABLE_FLAG
				| (DISPLAY3.equals(selectedDevice) ? ImageScreen.SELECTED_FLAG : 0)));
		return screens;
	}

	private static void selectableScreens_OnlySelectableInOrder() {
		List<ImageScreen> selectable = ImageScreenChoice.selectableScreens(screens(""));
		String names = names(selectable);
		check("selectableScreens_OnlySelectableInOrder", (DISPLAY2 + "," + DISPLAY3).equals(names), "got " + names);
	}

	private static void initialChoice_ReportedSelected_WinsOverPreference() {
		checkChoice("initialChoice_ReportedSelected_WinsOverPreference", DISPLAY3,
				ImageScreenChoice.initialChoice(screens(DISPLAY3), DISPLAY2));
	}

	private static void initialChoice_NoneSelected_Preferred() {
		checkChoice("initialChoice_NoneSelected_Preferred", DISPLAY3,
				ImageScreenChoice.initialChoice(screens(""), DISPLAY3));
	}

	private static void initialChoice_NoneSelectedNoPreference_First() {
		checkChoice("initialChoice_NoneSelectedNoPreference_First", DISPLAY2,
				ImageScreenChoice.initialChoice(screens(""), null));
	}

	private static void initialChoice_PreferredNotSelectable_First() {
		checkChoice("initialChoice_PreferredNotSelectable_First", DISPLAY2,
				ImageScreenChoice.initialChoice(screens(""), DISPLAY1));
	}

	private static void initialChoice_NoSelectableScreen_Null() {
		List<ImageScreen> onlyPrimary = new ArrayList<ImageScreen>();
		onlyPrimary.add(new ImageScreen(DISPLAY1, 1920, 1080, ImageScreen.PRIMARY_FLAG));
		ImageScreen choice = ImageScreenChoice.initialChoice(onlyPrimary, DISPLAY1);
		check("initialChoice_NoSelectableScreen_Null", choice == null, "got " + (choice == null ? "null" : choice.getDeviceName()));
	}

	private static void displayName_StripsDevicePrefix() {
		String name = ImageScreenChoice.displayName(new ImageScreen(DISPLAY2, 2560, 1440, ImageScreen.SELECTABLE_FLAG));
		check("displayName_StripsDevicePrefix", "DISPLAY2 (2560 x 1440)".equals(name), "got " + name);
	}

	private static void displayName_OtherName_Unchanged() {
		String name = ImageScreenChoice.displayName(new ImageScreen("Monitor", 800, 600, ImageScreen.SELECTABLE_FLAG));
		check("displayName_OtherName_Unchanged", "Monitor (800 x 600)".equals(name), "got " + name);
	}

	private static String names(List<ImageScreen> screens) {
		StringBuilder builder = new StringBuilder();
		for (ImageScreen screen : screens) {
			if (builder.length() > 0)
				builder.append(',');
			builder.append(screen.getDeviceName());
		}
		return builder.toString();
	}

	private static void checkChoice(String name, String expectedDevice, ImageScreen choice) {
		String actual = choice == null ? "null" : choice.getDeviceName();
		check(name, expectedDevice.equals(actual), "expected " + expectedDevice + ", got " + actual);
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
}
