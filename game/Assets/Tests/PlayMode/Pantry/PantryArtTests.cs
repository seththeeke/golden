using System.Collections;
using Golden.Runtime.Pantry;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Pantry
{
    /// <summary>docs/specs/29-pantry-menu.md section 3.3: every cell of the pantry shows its image.</summary>
    public sealed class PantryArtTests : InputTestFixture
    {
        private const int ImageSize = 512;

        private PlayerTestSupport _player = new PlayerTestSupport();

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            DevMarket.Enabled = false;
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator EveryPlaygroundCellShowsItsImage()
        {
            DevMarket.Enabled = true;
            yield return _player.Load();
            yield return CheckEveryCell();
        }

        [UnityTest]
        public IEnumerator EveryHouseCellShowsItsImage()
        {
            yield return _player.Load("House", false);
            yield return CheckEveryCell();
        }

        private IEnumerator CheckEveryCell()
        {
            var panel = Object.FindAnyObjectByType<PantryPanel>();
            Assert.IsNotNull(panel, "the scene has no PantryPanel");
            panel.Open();
            yield return null;
            var checkedCells = 0;
            foreach (var column in _player.Session.Market.Columns())
            {
                foreach (var cell in column.Cells)
                {
                    panel.Select(cell.OfferId, cell.Level);
                    var image = panel.DetailImage;
                    Assert.IsNotNull(image, $"{cell.OfferId} has no image");
                    Assert.AreEqual(ImageSize, image!.width, cell.OfferId.Value);
                    Assert.AreEqual(ImageSize, image.height, cell.OfferId.Value);
                    checkedCells++;
                }
            }

            Assert.Greater(checkedCells, 20, "the pantry has fewer cells than its columns hold");
            panel.Close();
        }
    }
}
