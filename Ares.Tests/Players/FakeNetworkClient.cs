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
using Ares.Players;

namespace Ares.Tests.Players
{
    /// <summary>A network client (player host) that does nothing: like the command line player, no image display.</summary>
    internal class FakeNetworkClient : INetworkClient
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

    /// <summary>A player host with an image display (like the GUI Player).</summary>
    internal sealed class FakeImageNetworkClient : FakeNetworkClient, IImageControlClient
    {
        public void SetImageDisplay(bool enabled, String screenId) { }
        public void HideAllImages() { }
    }
}
