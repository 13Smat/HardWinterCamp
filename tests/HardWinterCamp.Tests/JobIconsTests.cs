using System;
using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class JobIconsTests
    {
        static Survivor Healthy(Job job = Job.Unassigned, Trait trait = Trait.Steady)
        {
            return new Survivor { Id = 1, Name = "Mara Venn", Alive = true, Health = 100, Job = job, Trait = trait };
        }

        [Fact]
        public void Each_job_has_a_distinct_well_formed_pixel_icon()
        {
            Assert.Equal(new[] { Job.Wood, Job.Food, Job.Heat, Job.Scout, Job.Rest }, JobIcons.Jobs);
            var seen = new HashSet<string>();
            foreach (Job job in JobIcons.Jobs)
            {
                string[] p = JobIcons.Pattern(job);
                Assert.Equal(JobIcons.Size, p.Length);
                int filled = 0;
                foreach (string row in p)
                {
                    Assert.Equal(JobIcons.Size, row.Length);
                    foreach (char c in row)
                    {
                        Assert.True(c == '#' || c == '.');
                        if (c == '#') filled++;
                    }
                }
                Assert.InRange(filled, 20, JobIcons.Size * JobIcons.Size - 20);
                Assert.True(seen.Add(string.Join("/", p)), job + " repeats another icon");
            }
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1281, 721)]
        [InlineData(1600, 900)]
        [InlineData(1920, 1080)]
        public void Icons_are_crisp_centered_and_inside_their_buttons(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            for (int i = 0; i < 6; i++)
            {
                AssignmentRow row = CampUiLayout.Row(l, i);
                Assert.True(CampUiLayout.RowFits(l, row));
                foreach (UiRect b in row.Jobs)
                {
                    UiRect icon = JobIcons.IconRect(b);
                    Assert.Equal(24f, icon.W);
                    Assert.Equal(icon.W, icon.H);
                    Assert.Equal((float)Math.Floor(icon.X), icon.X);
                    Assert.Equal((float)Math.Floor(icon.Y), icon.Y);
                    Assert.True(icon.X >= b.X + 2 && icon.Right <= b.Right - 2);
                    Assert.True(icon.Y >= b.Y + 2 && icon.Bottom <= b.Bottom - 2);
                    Assert.InRange(Math.Abs((icon.X + icon.W / 2) - (b.X + b.W / 2)), 0f, 0.5f);
                    Assert.InRange(Math.Abs((icon.Y + icon.H / 2) - (b.Y + b.H / 2)), 0f, 0.5f);
                    Assert.True(b.Y >= row.Row.Y && b.Bottom <= row.Row.Bottom);
                }
            }
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        public void Hit_areas_cover_whole_buttons_and_exclude_gaps(int w, int h)
        {
            AssignmentRow row = CampUiLayout.Row(CampUiLayout.Compute(w, h), 0);
            for (int i = 0; i < JobIcons.Jobs.Length; i++)
            {
                UiRect b = row.Jobs[i];
                Job expected = JobIcons.Jobs[i];
                Assert.Equal(expected, JobIcons.Hit(row, b.X, b.Y));
                Assert.Equal(expected, JobIcons.Hit(row, b.X + b.W / 2, b.Y + b.H / 2));
                Assert.Equal(expected, JobIcons.Hit(row, b.Right - 0.1f, b.Bottom - 0.1f));
                Assert.Equal(Job.Unassigned, JobIcons.Hit(row, b.Right, b.Y + 1));
                Assert.Equal(Job.Unassigned, JobIcons.Hit(row, b.X + 1, b.Bottom));
                Assert.Equal(Job.Unassigned, JobIcons.Hit(row, b.X - 0.1f, b.Y + 1));
                Assert.Equal(Job.Unassigned, JobIcons.Hit(row, b.X + 1, b.Y - 0.1f));
            }
            Assert.Equal(Job.Unassigned, JobIcons.Hit(row, row.Name.X + 1, row.Name.Y + 1));
        }

        [Fact]
        public void Buttons_show_selected_hover_and_disabled_states()
        {
            Survivor s = Healthy(Job.Wood);
            Assert.Equal(JobButtonState.Selected, JobIcons.State(s, Job.Wood, false));
            Assert.Equal(JobButtonState.Selected, JobIcons.State(s, Job.Wood, true));
            Assert.Equal(JobButtonState.Normal, JobIcons.State(s, Job.Food, false));
            Assert.Equal(JobButtonState.Hover, JobIcons.State(s, Job.Food, true));

            s.Job = Job.Rest;
            s.ForcedRestToday = true;
            foreach (Job job in JobIcons.Jobs)
            {
                JobButtonState expected = job == Job.Rest ? JobButtonState.Selected : JobButtonState.Disabled;
                Assert.Equal(expected, JobIcons.State(s, job, false));
                Assert.Equal(expected, JobIcons.State(s, job, true));
            }

            // Being sick alone has never disabled assignments; only forced rest does.
            s.ForcedRestToday = false;
            s.Sick = true;
            foreach (Job job in JobIcons.Jobs) Assert.True(JobIcons.Enabled(s, job));

            s.Alive = false;
            foreach (Job job in JobIcons.Jobs) Assert.Equal(JobButtonState.Disabled, JobIcons.State(s, job, false));
        }

        [Theory]
        [InlineData(JobButtonState.Normal)]
        [InlineData(JobButtonState.Hover)]
        [InlineData(JobButtonState.Selected)]
        public void Enabled_icons_have_high_contrast(JobButtonState state)
        {
            Assert.True(JobIcons.Contrast(JobIcons.Foreground(state), JobIcons.Background(state)) >= 7.0);
        }

        [Fact]
        public void Disabled_icons_are_dimmer_but_still_visible()
        {
            double disabled = JobIcons.Contrast(JobIcons.Foreground(JobButtonState.Disabled), JobIcons.Background(JobButtonState.Disabled));
            double normal = JobIcons.Contrast(JobIcons.Foreground(JobButtonState.Normal), JobIcons.Background(JobButtonState.Normal));
            Assert.True(disabled >= 3.0);
            Assert.True(disabled < normal);
            Assert.True(JobIcons.Foreground(JobButtonState.Disabled).R < JobIcons.Foreground(JobButtonState.Normal).R);
            Assert.Equal(245, JobIcons.Background(JobButtonState.Selected).R);
            Assert.Equal(173, JobIcons.Background(JobButtonState.Selected).G);
            Assert.Equal(46, JobIcons.Background(JobButtonState.Selected).B);
        }

        [Fact]
        public void Contrast_matches_black_and_white_reference()
        {
            Assert.Equal(21.0, JobIcons.Contrast(new UiColor(0, 0, 0), new UiColor(255, 255, 255)), 6);
            Assert.Equal(1.0, JobIcons.Contrast(new UiColor(80, 90, 100), new UiColor(80, 90, 100)), 6);
        }

        [Theory]
        [InlineData(Trait.Woodwise, Job.Wood, "Woodwise")]
        [InlineData(Trait.Forager, Job.Food, "Forager")]
        [InlineData(Trait.Hearthwise, Job.Heat, "Hearthwise")]
        [InlineData(Trait.Pathfinder, Job.Scout, "Pathfinder")]
        public void Tooltip_names_the_job_and_adds_only_the_matching_trait(Trait trait, Job bonus, string traitName)
        {
            Survivor s = Healthy(Job.Unassigned, trait);
            foreach (Job job in JobIcons.Jobs)
            {
                string tip = JobIcons.Tooltip(s, job);
                if (job == bonus)
                {
                    Assert.StartsWith(JobIcons.Name(job) + " - " + traitName + ": ", tip);
                }
                else
                {
                    Assert.Equal(JobIcons.Name(job), tip);
                }
            }
        }

        [Fact]
        public void Tooltip_keeps_trait_and_explains_forced_rest()
        {
            Survivor s = Healthy(Job.Rest, Trait.Woodwise);
            s.Sick = true;
            Assert.Equal("Rest\nMara Venn is sick", JobIcons.Tooltip(s, Job.Rest));
            s.ForcedRestToday = true;
            string tip = JobIcons.Tooltip(s, Job.Wood);
            Assert.Equal("Wood - Woodwise: +1 wood when gathering wood\nMara Venn must rest today", tip);
            Assert.Equal("Food", JobIcons.Tooltip(Healthy(Job.Unassigned, Trait.Newcomer), Job.Food));
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        public void Tooltips_stay_on_screen(int w, int h)
        {
            Survivor s = Healthy(Job.Rest, Trait.Pathfinder);
            s.ForcedRestToday = true;
            string tip = JobIcons.Tooltip(s, Job.Scout);
            foreach (float x in new[] { 0f, 20f, w / 2f, w - 1f })
            {
                foreach (float y in new[] { 0f, 100f, h - 1f })
                {
                    UiRect b = JobIcons.TooltipRect(tip, x, y, w, h);
                    Assert.True(b.X >= 0 && b.Y >= 0 && b.Right <= w && b.Bottom <= h);
                    Assert.Equal(52f, b.H);
                }
            }
        }

        [Fact]
        public void Display_names_remain_valid_playtest_job_names()
        {
            string[] names = { "Wood", "Food", "Heat", "Scout", "Rest" };
            for (int i = 0; i < names.Length; i++)
            {
                Assert.Equal(names[i], JobIcons.Name(JobIcons.Jobs[i]));
                PlaytestCommand command;
                string error;
                Assert.True(PlaytestCommandParser.TryParse("assign 1 " + names[i].ToLowerInvariant(), out command, out error), error);
                Assert.Equal(JobIcons.Jobs[i], command.Job.Value);
            }
        }
    }
}
