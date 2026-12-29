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
using System.Collections.Generic;
using System.Linq;
using Ares.Data;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Playing
{
    [TestClass]
    public class ImageCompositionTests
    {
        private static readonly ImageItem Idle = new ImageItem(@"C:\Img\idle.jpg", ImageFitMode.Fill, 100);
        private static readonly ImageItem Tavern = new ImageItem(@"C:\Img\tavern.jpg", ImageFitMode.Fit, 100);
        private static readonly ImageItem Letter = new ImageItem(@"C:\Img\letter.png", ImageFitMode.Fit, 40);
        private static readonly ImageItem Map = new ImageItem(@"C:\Img\map.png", ImageFitMode.Fit, 60);

        private readonly object m_OwnerA = new object();
        private readonly object m_OwnerB = new object();

        [TestMethod]
        public void Empty_NoBackgroundNoOverlays()
        {
            ImageCompositionSnapshot snapshot = new ImageComposition().GetSnapshot();

            Assert.IsNull(snapshot.Background);
            Assert.AreEqual(0, snapshot.Overlays.Count);
        }

        [TestMethod]
        public void Reset_ShowsIdleWithoutOverlays()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);

            composition.Reset(Idle);

            Assert.AreSame(Idle, composition.GetSnapshot().Background);
            Assert.AreEqual(0, composition.GetSnapshot().Overlays.Count);
        }

        [TestMethod]
        public void SetIdleImage_WhileIdle_UpdatesBackground()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);

            composition.SetIdleImage(Map);

            Assert.AreSame(Map, composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void SetIdleImage_WhileOtherBackground_KeepsBackground()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);
            composition.SetBackground(Tavern, false, null);

            composition.SetIdleImage(Map);

            Assert.AreSame(Tavern, composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void SetBackground_ReplacesBackground()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);

            composition.SetBackground(Tavern, false, null);

            Assert.AreSame(Tavern, composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void SetBackground_HideOverlays_RemovesThemAndReturnsTheirOwners()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Map, m_OwnerB);

            IList<object> owners = composition.SetBackground(Tavern, true, null);

            CollectionAssert.AreEquivalent(new[] { m_OwnerA, m_OwnerB }, owners.ToArray());
            Assert.AreEqual(0, composition.GetSnapshot().Overlays.Count);
        }

        [TestMethod]
        public void SetBackground_HideOverlays_KeepsOverlaysOfExceptedOwner()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Map, m_OwnerB);

            IList<object> owners = composition.SetBackground(Tavern, true, m_OwnerA);

            CollectionAssert.AreEqual(new[] { m_OwnerB }, owners.ToArray());
            CollectionAssert.AreEqual(new[] { Letter }, composition.GetSnapshot().Overlays.ToArray());
        }

        [TestMethod]
        public void SetBackground_NoHide_KeepsOverlays()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);

            IList<object> owners = composition.SetBackground(Tavern, false, null);

            Assert.AreEqual(0, owners.Count);
            CollectionAssert.AreEqual(new[] { Letter }, composition.GetSnapshot().Overlays.ToArray());
        }

        [TestMethod]
        public void AddOverlay_AppendsInOrder()
        {
            ImageComposition composition = new ImageComposition();

            composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Map, m_OwnerB);

            CollectionAssert.AreEqual(new[] { Letter, Map }, composition.GetSnapshot().Overlays.ToArray());
        }

        [TestMethod]
        public void TwoOwnersSameFile_TwoOverlays()
        {
            ImageComposition composition = new ImageComposition();

            int first = composition.AddOverlay(Letter, m_OwnerA);
            int second = composition.AddOverlay(Letter, m_OwnerB);

            Assert.AreNotEqual(first, second);
            Assert.AreEqual(2, composition.GetSnapshot().Overlays.Count);
        }

        [TestMethod]
        public void RemoveOverlays_KeepsOthersInOrder()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Tavern, m_OwnerA);
            int letter = composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Map, m_OwnerB);

            bool removed = composition.RemoveOverlays(new[] { letter });

            Assert.IsTrue(removed);
            CollectionAssert.AreEqual(new[] { Tavern, Map }, composition.GetSnapshot().Overlays.ToArray());
        }

        [TestMethod]
        public void RemoveOverlays_UnknownHandle_ReturnsFalse()
        {
            ImageComposition composition = new ImageComposition();
            int letter = composition.AddOverlay(Letter, m_OwnerA);
            composition.RemoveOverlays(new[] { letter });

            bool removedAgain = composition.RemoveOverlays(new[] { letter });

            Assert.IsFalse(removedAgain);
        }

        [TestMethod]
        public void HideAll_ShowsIdle_ReturnsDistinctOwners()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);
            composition.SetBackground(Tavern, false, null);
            composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Map, m_OwnerA);
            composition.AddOverlay(Letter, m_OwnerB);

            IList<object> owners = composition.HideAll();

            CollectionAssert.AreEquivalent(new[] { m_OwnerA, m_OwnerB }, owners.ToArray());
            Assert.AreSame(Idle, composition.GetSnapshot().Background);
            Assert.AreEqual(0, composition.GetSnapshot().Overlays.Count);
        }

        [TestMethod]
        public void AddOverlay_NullOwner_Throws()
        {
            Assert.ThrowsExactly<System.ArgumentNullException>(() => new ImageComposition().AddOverlay(Letter, null));
        }

        [TestMethod]
        public void SetBackground_HideOverlays_OwnerWithSeveralOverlays_AllRemovedOwnerOnce()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Map, m_OwnerA);

            IList<object> owners = composition.SetBackground(Tavern, true, null);

            CollectionAssert.AreEqual(new[] { m_OwnerA }, owners.ToArray());
            Assert.AreEqual(0, composition.GetSnapshot().Overlays.Count);
        }

        [TestMethod]
        public void SetBackground_HideOverlays_ExceptedOwnerWithSeveralOverlays_AllKept()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);
            composition.AddOverlay(Tavern, m_OwnerB);
            composition.AddOverlay(Map, m_OwnerA);

            composition.SetBackground(Idle, true, m_OwnerA);

            CollectionAssert.AreEqual(new[] { Letter, Map }, composition.GetSnapshot().Overlays.ToArray());
        }

        [TestMethod]
        public void RemoveOverlays_HandleFromBeforeReset_DoesNotRemoveNewOverlay()
        {
            ImageComposition composition = new ImageComposition();
            int oldHandle = composition.AddOverlay(Letter, m_OwnerA);
            composition.Reset(Idle);
            composition.AddOverlay(Map, m_OwnerB);

            bool removed = composition.RemoveOverlays(new[] { oldHandle });

            Assert.IsFalse(removed);
            CollectionAssert.AreEqual(new[] { Map }, composition.GetSnapshot().Overlays.ToArray());
        }

        [TestMethod]
        public void SetIdleImage_AfterHideAll_UpdatesBackground()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);
            composition.SetBackground(Tavern, false, null);
            composition.HideAll();

            composition.SetIdleImage(Map);

            Assert.AreSame(Map, composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void Reset_NoIdleImage_ShowsBlack()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);
            composition.SetBackground(Tavern, false, null);

            composition.Reset(null);

            Assert.IsNull(composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void SetIdleImage_NoneWhileIdle_ShowsBlack()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(Idle);

            composition.SetIdleImage(null);

            Assert.IsNull(composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void SetIdleImage_SameItemAsCurrentBackground_ButNotIdle_KeepsBackground()
        {
            ImageComposition composition = new ImageComposition();
            composition.Reset(null);
            composition.SetBackground(Tavern, false, null);

            composition.SetIdleImage(Map);

            Assert.AreSame(Tavern, composition.GetSnapshot().Background);
        }

        [TestMethod]
        public void Snapshot_NotChangedByLaterChanges()
        {
            ImageComposition composition = new ImageComposition();
            composition.AddOverlay(Letter, m_OwnerA);
            ImageCompositionSnapshot before = composition.GetSnapshot();

            composition.SetBackground(Tavern, false, null);
            composition.AddOverlay(Map, m_OwnerB);

            Assert.IsNull(before.Background);
            CollectionAssert.AreEqual(new[] { Letter }, before.Overlays.ToArray());
        }
    }
}
