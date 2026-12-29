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
using System;
using System.Collections.Generic;
using Ares.Players;
using Ares.Players.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Players
{
    /// <summary>
    /// Checks of the image commands of the web API (PUT /api/images/display,
    /// POST /api/images/hide) against the reported screens.
    /// </summary>
    [TestClass]
    public class ImageCommandsTests
    {
        private const string Primary = "P|0,0,1920x1080";
        private const string Second = "S|1920,0,1280x1024";
        private const string Third = "T|3200,0,800x600";

        private static WebNetwork CreateNetwork(INetworkClient client, string chosenScreen)
        {
            WebNetwork network = new WebNetwork(client);
            network.InformClientOfImages(new ImageScreens(true, chosenScreen, new List<ImageScreenInfo>
            {
                new ImageScreenInfo(Primary, "P", 1920, 1080, true, false, false),
                new ImageScreenInfo(Second, "S", 1280, 1024, false, true, chosenScreen == Second),
                // the Player's window is on it
                new ImageScreenInfo(Third, "T", 800, 600, false, false, false),
            }));
            return network;
        }

        [TestMethod]
        public void NoImageDisplay_Conflict()
        {
            WebNetwork network = new WebNetwork(new FakeImageNetworkClient());
            string screen;

            Assert.AreEqual(StatusCodes.Status409Conflict, network.CheckImageDisplayRequest(Second, out screen), "nothing reported yet");
            Assert.AreEqual(StatusCodes.Status409Conflict, network.CheckImagesAvailable());
        }

        /// <summary>The command line player: no image display, even if something reported screens.</summary>
        [TestMethod]
        public void ClientWithoutImageDisplay_Conflict()
        {
            WebNetwork network = CreateNetwork(new FakeNetworkClient(), Second);
            string screen;

            Assert.AreEqual(StatusCodes.Status409Conflict, network.CheckImageDisplayRequest(Second, out screen));
            Assert.AreEqual(StatusCodes.Status409Conflict, network.CheckImagesAvailable());
        }

        [TestMethod]
        public void SelectableScreen_Accepted()
        {
            WebNetwork network = CreateNetwork(new FakeImageNetworkClient(), String.Empty);
            string screen;

            Assert.AreEqual(StatusCodes.Status204NoContent, network.CheckImageDisplayRequest(Second, out screen));
            Assert.AreEqual(Second, screen);
            Assert.AreEqual(StatusCodes.Status204NoContent, network.CheckImagesAvailable());
        }

        /// <summary>
        /// The player keeps its own chosen screen: the reported one may be
        /// older (e.g. just changed in the player's settings).
        /// </summary>
        [TestMethod]
        public void NoScreenGiven_LeftToThePlayer()
        {
            WebNetwork network = CreateNetwork(new FakeImageNetworkClient(), Second);
            string screen;

            Assert.AreEqual(StatusCodes.Status204NoContent, network.CheckImageDisplayRequest(null, out screen));
            Assert.IsNull(screen, "the reported screen may be outdated");
        }

        /// <summary>Like the screen selection: ids are compared without case.</summary>
        [TestMethod]
        public void ScreenIdOtherCase_Accepted()
        {
            WebNetwork network = CreateNetwork(new FakeImageNetworkClient(), String.Empty);
            string screen;

            Assert.AreEqual(StatusCodes.Status204NoContent, network.CheckImageDisplayRequest(Second.ToLowerInvariant(), out screen));
            Assert.AreEqual(Second, screen);
        }

        /// <summary>Switching the display on or off while the chosen monitor is unplugged keeps it chosen.</summary>
        [TestMethod]
        public void ChosenScreenNotAttached_Accepted()
        {
            WebNetwork network = CreateNetwork(new FakeImageNetworkClient(), "gone|0,0,10x10");
            string screen;

            Assert.AreEqual(StatusCodes.Status204NoContent, network.CheckImageDisplayRequest("gone|0,0,10x10", out screen));
            Assert.AreEqual("gone|0,0,10x10", screen);
        }

        [TestMethod]
        public void UnknownScreen_NotFound()
        {
            WebNetwork network = CreateNetwork(new FakeImageNetworkClient(), Second);
            string screen;

            Assert.AreEqual(StatusCodes.Status404NotFound, network.CheckImageDisplayRequest("X|0,0,1x1", out screen));
        }

        [TestMethod]
        public void PrimaryOrExcludedScreen_BadRequest()
        {
            WebNetwork network = CreateNetwork(new FakeImageNetworkClient(), Second);
            string screen;

            Assert.AreEqual(StatusCodes.Status400BadRequest, network.CheckImageDisplayRequest(Primary, out screen), "primary");
            Assert.AreEqual(StatusCodes.Status400BadRequest, network.CheckImageDisplayRequest(Third, out screen), "excluded");
        }
    }
}
