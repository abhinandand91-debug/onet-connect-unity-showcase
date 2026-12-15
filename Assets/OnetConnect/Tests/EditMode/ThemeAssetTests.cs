using System.Linq;
using NUnit.Framework;
using Onet.Data;
using UnityEditor;
using UnityEngine;

namespace Onet.Tests
{
    /// <summary>Guards the art pipeline: themes are complete, distinct, and big enough for every level.</summary>
    public class ThemeAssetTests
    {
        const string Data = "Assets/OnetConnect/Data";

        static LevelDatabase Db() => AssetDatabase.LoadAssetAtPath<LevelDatabase>(Data + "/LevelDatabase.asset");

        [Test]
        public void EveryChapter_HasItsOwnCompleteTheme()
        {
            var db = Db();
            Assert.NotNull(db);
            Assert.GreaterOrEqual(db.chapters.Count, 3);
            var themes = db.chapters.Select(chapter => chapter.theme).ToList();
            Assert.IsTrue(themes.All(chapterTheme => chapterTheme != null), "chapter without a theme");
            Assert.AreEqual(themes.Distinct().Count(), themes.Count, "chapters share a theme");
            foreach (var chapterTheme in themes)
            {
                Assert.GreaterOrEqual(chapterTheme.IconCount, 28, chapterTheme.name);
                Assert.IsTrue(chapterTheme.icons.All(icon => icon != null), $"{chapterTheme.name} has a missing icon");
                Assert.AreEqual(chapterTheme.IconCount, chapterTheme.icons.Distinct().Count(), $"{chapterTheme.name} repeats an icon");
                Assert.GreaterOrEqual(chapterTheme.happyIcons.Length, chapterTheme.IconCount, $"{chapterTheme.name} happy variants");
                Assert.NotNull(chapterTheme.tileSelected);
                Assert.NotNull(chapterTheme.tileHint);
                Assert.NotNull(chapterTheme.tileBackground);
                Assert.IsTrue(chapterTheme.selectedFrame != null || chapterTheme.tileSelected != null, $"{chapterTheme.name} has no selection look");
                Assert.NotNull(chapterTheme.pathStarSprite);
                Assert.NotNull(chapterTheme.background);
            }
        }

        [Test]
        public void EveryLevel_FitsItsThemeIconCount()
        {
            var db = Db();
            foreach (var level in db.levels)
            {
                var theme = db.ThemeFor(level);
                Assert.NotNull(theme, $"level {level.levelNumber} has no theme");
                Assert.LessOrEqual(level.tileTypes, theme.IconCount, $"level {level.levelNumber}");
            }
        }

        [Test]
        public void SpriteAtlases_Exist_ForEveryTheme()
        {
            foreach (var atlasName in new[] { "Fruits", "Sweets", "Flowers", "Common", "CuteIcons", "CuteHappy", "CuteChrome" })
            {
                Assert.NotNull(AssetDatabase.LoadMainAssetAtPath($"Assets/OnetConnect/Atlases/Atlas_{atlasName}.spriteatlasv2"), atlasName);
            }
        }
    }

    public class BoosterIconTests
    {
        [Test]
        public void EveryBooster_HasAnIcon()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/OnetConnect/Data/GameConfig.asset");
            foreach (var booster in config.boosters)
            {
                Assert.NotNull(booster.icon, booster.type.ToString());
            }
        }
    }
}
