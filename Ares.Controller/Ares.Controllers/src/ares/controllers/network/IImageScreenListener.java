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

import java.util.List;

/**
 * Implemented by an INetworkClient that supports image display. Only then
 * does the connection ask the player for its screens (command 17).
 */
public interface IImageScreenListener {

	/**
	 * The player reported its image display state (message 21): after the
	 * request, after a set-display command, and when its screens change.
	 * <p>
	 * Called on the connection's listen thread. Don't call back into the
	 * connection from here (e.g. setImageDisplay): on a write error it waits for
	 * the listen thread to end, which is the calling thread. Dispatch to the UI
	 * thread instead. The list is never changed afterwards.
	 * @param firstListOfConnection true for the first list after a (re)connect,
	 *        see ImageScreenProtocol.needsResend
	 */
	void imageScreensChanged(boolean enabled, List<ImageScreen> screens, boolean firstListOfConnection);
}
