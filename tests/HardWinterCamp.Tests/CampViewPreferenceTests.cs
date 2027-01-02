using System;
using System.IO;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class CampViewPreferenceTests
    {
        [Fact]
        public void Fresh_settings_start_in_3D_and_save_the_current_version()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hwc-view-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path = Path.Combine(dir, CampViewPreference.FileName);
                string warning;
                CampViewPreference pref = CampViewPreference.Load(path, out warning);
                Assert.Null(warning);
                Assert.True(pref.Use3D);
                Assert.False(pref.ExplicitChoice);
                Assert.Contains("version=1", File.ReadAllText(path));
                Assert.False(CampViewPreference.Parse(File.ReadAllText(path)).NeedsSave);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Theory]
        [InlineData("false")]
        [InlineData("true")]
        [InlineData("0")]
        [InlineData("1")]
        [InlineData("2d")]
        [InlineData("use3d=false")]
        [InlineData("view=2d")]
        [InlineData("view=2d\nexplicit=0")]
        [InlineData("version=1\nview=nonsense\nexplicit=1")]
        [InlineData("")]
        public void Legacy_or_unmarked_settings_migrate_once_to_3D_and_keep_later_choices(string legacy)
        {
            string dir = Path.Combine(Path.GetTempPath(), "hwc-view-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path = Path.Combine(dir, CampViewPreference.FileName);
                File.WriteAllText(path, legacy);
                string warning;
                CampViewPreference migrated = CampViewPreference.Load(path, out warning);
                Assert.Null(warning);
                Assert.True(migrated.Use3D);
                Assert.False(migrated.ExplicitChoice);
                Assert.Contains("version=1", File.ReadAllText(path));

                migrated.Choose(false);
                migrated.Save(path, out warning);
                Assert.Null(warning);

                CampViewPreference again = CampViewPreference.Load(path, out warning);
                Assert.False(again.Use3D);
                Assert.True(again.ExplicitChoice);
                Assert.False(again.NeedsSave);

                CampViewPreference third = CampViewPreference.Load(path, out warning);
                Assert.False(third.Use3D);

                third.Choose(true);
                third.Save(path, out warning);
                Assert.True(CampViewPreference.Load(path, out warning).Use3D);

                third.Choose(false);
                third.ResetToDefault();
                third.Save(path, out warning);
                CampViewPreference reset = CampViewPreference.Load(path, out warning);
                Assert.True(reset.Use3D);
                Assert.False(reset.ExplicitChoice);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void Explicitly_marked_choice_is_preserved()
        {
            CampViewPreference pref = CampViewPreference.Parse("view=2d\r\nexplicit=1\r\n");
            Assert.False(pref.Use3D);
            Assert.True(pref.ExplicitChoice);
            Assert.True(pref.NeedsSave);
            CampViewPreference saved = CampViewPreference.Parse(pref.Serialize());
            Assert.False(saved.Use3D);
            Assert.False(saved.NeedsSave);
        }

        [Fact]
        public void Default_and_empty_values_are_3D()
        {
            Assert.True(new CampViewPreference().Use3D);
            Assert.True(CampViewPreference.Parse(null).Use3D);
        }

        [Fact]
        public void Tips_explain_folded_assignments_in_3D_and_leave_2D_text_unchanged()
        {
            foreach (TipDef tip in ContextualTips.All)
            {
                Assert.Same(tip, ContextualTips.ForView(tip, false, false));
                TipDef shown = ContextualTips.ForView(tip, true, true);
                Assert.Equal(tip.Id, shown.Id);
            }
            TipDef needs = ContextualTips.Get(TipId.Needs);
            Assert.Contains("Tab", ContextualTips.ForView(needs, true, true).Body);
            Assert.DoesNotContain("Tab", needs.Body);
            Assert.Contains("Tab", ContextualTips.ForView(ContextualTips.Get(TipId.Expeditions), true, true).Body);
        }
    }
}
