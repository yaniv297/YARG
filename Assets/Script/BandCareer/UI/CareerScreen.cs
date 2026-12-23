using System;
using System.Collections.Generic;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    public enum CareerTab
    {
        None,
        Home,
        Repertoire,
        Live,
        Records,
        Fans,
        Management,
        /// <summary>The world beyond the band: charts, news, other bands, places (12-21).</summary>
        World,
    }

    /// <summary>What a button does on a screen, and its label's key in the language files (Menu.BandCareer.*).</summary>
    public readonly struct CareerButton
    {
        public readonly MenuAction Action;
        public readonly string Label;
        public readonly Action Run;

        public CareerButton(MenuAction action, string label, Action run)
        {
            Action = action;
            Label = label;
            Run = run;
        }
    }

    /// <summary>
    /// One career screen. It's a plain object that outlives scene changes, so a song can be played and the screen comes
    /// back as it was; only what it draws (<see cref="Build"/>) is made again.
    /// </summary>
    public abstract class CareerScreen
    {
        protected CareerMenu Host { get; private set; }
        protected RectTransform Body { get; private set; }

        /// <summary>The section this belongs to. Sections show the band's header and switch with Left and Right.</summary>
        public virtual CareerTab Tab => CareerTab.None;
        /// <summary>The big title when there's no band header.</summary>
        public virtual string Title => "";
        public virtual string Eyebrow => "Band Career";
        /// <summary>The wash behind it.</summary>
        public virtual CareerMood Mood => CareerTheme.Everyday;
        /// <summary>True shows the band's header (name, date, money, week).</summary>
        public virtual bool ShowsBand => Tab != CareerTab.None;
        /// <summary>True when the screen draws its own title, from the very top: no header above it.</summary>
        public virtual bool OwnsTop => false;

        public void Attach(CareerMenu host, RectTransform body)
        {
            Host = host;
            Body = body;
            Build(body);
        }

        public virtual void Detach()
        {
            Body = null;
        }

        /// <summary>Draws the screen into an empty body. Called each time it's shown and by <see cref="Redraw"/>.</summary>
        protected abstract void Build(RectTransform body);

        /// <summary>Every button that works right now. Up, Down, Red and the section buttons have defaults.</summary>
        public abstract IEnumerable<CareerButton> Buttons();

        public virtual void Move(int step, bool repeat)
        {
        }

        public virtual void Back() => Host.Back();

        public virtual void Tick()
        {
        }

        /// <summary>The numbers behind what's selected, for the designer view (development builds only), or null.</summary>
        public virtual BandCareer.Sim.Breakdown Numbers() => null;

        /// <summary>Draws everything again after something changed.</summary>
        protected void Redraw() => Host.Redraw();
    }
}
