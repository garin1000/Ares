/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, tests added by Norbert Langermann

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
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// W4: the volumes stored in the settings must reach the player when the Editor starts.
    /// </summary>
    [TestClass]
    public class ApplyVolumesTests
    {
        [TestMethod]
        public void ApplyVolumes_SetsOverallMusicAndSoundVolume()
        {
            RecordingPlayer player = new RecordingPlayer();

            Ares.Editor.Actions.Playing.ApplyVolumes(player, 70, 20, 45);

            Assert.AreEqual(3, player.Volumes.Count, "all three volume targets must be set");
            Assert.AreEqual(70, player.Volumes[VolumeTarget.Both]);
            Assert.AreEqual(20, player.Volumes[VolumeTarget.Music]);
            Assert.AreEqual(45, player.Volumes[VolumeTarget.Sounds]);
        }

        private class RecordingPlayer : IPlayer
        {
            public Dictionary<VolumeTarget, int> Volumes { get; } = new Dictionary<VolumeTarget, int>();

            public void SetVolume(VolumeTarget target, int value)
            {
                Volumes[target] = value;
            }

            public void StopAll() { }

            public void SetMusicPath(String path) { }

            public void SetSoundPath(String path) { }

            public void SetImagePath(String path) { }
        }
    }
}
