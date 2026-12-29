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
using System.Text.Json;
using Ares.Players;
using Ares.Players.Web;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Players
{
    /// <summary>
    /// The image display in the web API's state: reported only by a player
    /// with an image display (GUI Player); the command line player never
    /// reports one, so its state says "not available".
    /// </summary>
    [TestClass]
    public class ImagesStateTests
    {
        [TestMethod]
        public void NewState_ImagesNotAvailable()
        {
            WebNetwork network = new WebNetwork(new FakeNetworkClient());

            JsonElement images = Images(network);

            Assert.IsFalse(images.GetProperty("available").GetBoolean());
            Assert.IsFalse(images.GetProperty("enabled").GetBoolean());
            Assert.AreEqual(String.Empty, images.GetProperty("screen").GetString());
            Assert.AreEqual(0, images.GetProperty("screens").GetArrayLength());
        }

        [TestMethod]
        public void InformClientOfImages_InTheState()
        {
            WebNetwork network = new WebNetwork(new FakeNetworkClient());

            network.InformClientOfImages(new ImageScreens(true, "S|1920,0,1280x1024", new List<ImageScreenInfo>
            {
                new ImageScreenInfo("P|0,0,1920x1080", "P", 1920, 1080, true, false, false),
                new ImageScreenInfo("S|1920,0,1280x1024", "S", 1280, 1024, false, true, true),
            }));

            JsonElement images = Images(network);
            Assert.IsTrue(images.GetProperty("available").GetBoolean(), "a player with a display must report it");
            Assert.IsTrue(images.GetProperty("enabled").GetBoolean());
            Assert.AreEqual("S|1920,0,1280x1024", images.GetProperty("screen").GetString());
            JsonElement screens = images.GetProperty("screens");
            Assert.AreEqual(2, screens.GetArrayLength());
            JsonElement primary = screens[0];
            Assert.AreEqual("P|0,0,1920x1080", primary.GetProperty("id").GetString());
            Assert.IsTrue(primary.GetProperty("primary").GetBoolean());
            Assert.IsFalse(primary.GetProperty("selectable").GetBoolean());
            Assert.IsFalse(primary.GetProperty("selected").GetBoolean());
            JsonElement second = screens[1];
            Assert.AreEqual("S", second.GetProperty("name").GetString());
            Assert.AreEqual(1280, second.GetProperty("width").GetInt32());
            Assert.AreEqual(1024, second.GetProperty("height").GetInt32());
            Assert.IsFalse(second.GetProperty("primary").GetBoolean());
            Assert.IsTrue(second.GetProperty("selectable").GetBoolean());
            Assert.IsTrue(second.GetProperty("selected").GetBoolean());
        }

        [TestMethod]
        public void InformClientOfImages_NullScreenId_Empty()
        {
            WebNetwork network = new WebNetwork(new FakeNetworkClient());

            network.InformClientOfImages(new ImageScreens(false, null, new List<ImageScreenInfo>()));

            JsonElement images = Images(network);
            Assert.IsTrue(images.GetProperty("available").GetBoolean());
            Assert.AreEqual(String.Empty, images.GetProperty("screen").GetString());
        }

        private static JsonElement Images(WebNetwork network)
        {
            using (JsonDocument state = JsonDocument.Parse(network.GetStateJson()))
            {
                return state.RootElement.GetProperty("images").Clone();
            }
        }

        private sealed class FakeNetworkClient : INetworkClient
        {
            public void KeyReceived(int key) { }
            public void VolumeReceived(Ares.Playing.VolumeTarget target, int value) { }
            public void ClientDataChanged(bool listenAgainAfterDisconnect) { }
            public String GetProjectsDirectory() { return String.Empty; }
            public void ProjectShallChange(String newProjectFile) { }
            public void PlayOtherMusic(Int32 elementId) { }
            public void SwitchElement(Int32 elementId) { }
            public void SetMusicRepeat(bool repeat) { }
            public void SwitchTag(Int32 categoryId, Int32 tagId, bool tagIsActive) { }
            public void DeactivateAllTags() { }
            public void SetTagCategoryCombination(Ares.Data.TagCategoryCombination categoryCombination) { }
            public void SetMusicTagsFading(Int32 fadeTime, bool onlyOnChange) { }
            public void SetPlayMusicOnAllSpeakers(bool onAllSpeakers) { }
            public void SetFadingOnPreviousNext(int option, int fadeTime) { }
            public void ChangeMode(String title) { }
            public void StateRequested() { }
        }
    }
}
