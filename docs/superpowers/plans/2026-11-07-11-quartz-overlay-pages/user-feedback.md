# User feedback on the new menu, first look in game (2026-11-07 evening): goes into plan 11 Task 1

Verbatim:
- "Toggling the on/off switches reanimates all switches on the page." (screenshot: the Features grid)
- "Overall, the UI size is a bit too small. Increase default UI scale."
- "Keep the Quartz icons in the side bar since they help a bit with navigation."
- "Also, some things aren't aligned to the edges cleanly." (screenshot: the Features filter row. The text field's right edge stops short of the cards' right edge, and the All/On/Off chips sit on their own line, also short of the card edge.)

## Controller findings
- **Switch reanimation.**
  - Cause: a tile toggle unloads or loads the feature, which bumps `NavRegistry.Version`. The Features page's Revision changes, so `Nav.Tick` rebuilds the page.
  - Every new switch calls `show(v)`, which runs `Anim.Move(knob, on, Fast)` (Facet/Controls.Values.cs ~:405-412). `Anim.Move` starts from `resolvedStyle.left`. On a detached or never-laid-out element that reads 0, not NaN, so every on-switch slides in from off. The comment at :407 assumes NaN.
  - Root fix in Facet: the first `show` of a switch (or any `show` while `knob.panel == null` or no layout yet) snaps `style.left` with no animation. Only later changes animate.
  - Also consider not rebuilding the whole Features page when only a feature's on/off changes. The tiles already read `Enabled` live.
- **Scale.** `QuartzShell.ApplyLook`: `Window.Scale = Conf.UIScale / 0.85f`. The classic default 0.85 maps to 1×. Raise the new menu's base: 0.85 maps to 1.2× (`Conf.UIScale / 0.85f * 1.2f`). The classic menu is untouched, since the old menu doesn't change.
  - The Settings check (FacetSelfTestChecks.Settings.cs:167,176) asserts `/0.85f`; update it.
  - InitialRect: an 80%-of-screen window at 1.2× fits less; check the default page still shows common settings without scrolling.
- **Sidebar icons.**
  - Quartz categories carry `NavCategory.Icon` (`UISprite`), `IconAsset` and `IconScale` (UI/Nav/NavCategory.cs).
  - Facet `NavItem` has no icon. Add `public Texture2D Icon` (or Background) to `NavItem`, drawn left of the title in the rail, using the theme's sizes and a muted tint, with the active item in Text colour. This is a new public member in unreleased Facet 0.2, which is fine.
  - Quartz passes the category's sprite texture. The top group (Home, Features) and app group (Profiles, Import, Settings) need icons too: use the classic menu's own icons where they exist, or none.
- **Edge alignment.**
  - The Features filter row is a page-level `Controls.Text` row plus a `Choice` row, not in a card. Their padding and right edge differ from the cards'.
  - Put the filter field and the chips in ONE toolbar row whose left and right edges match the cards' outer edges.
  - Audit every moved page (Home, Features, Settings, Effect Remover) for page-level rows that don't line up with the cards: the header, toolbars and description lines.
  - Add an in-game check: on each moved page, every direct child of the page content (header, cards, toolbar) has the same left `worldBound.xMin` and the same right `xMax`, ± 1 px.
- "I also don't quite like the square style switches." The user chose **"Pill + round knob"**: a fully rounded track and a circular knob. Everything else stays at 2px corners.
  - This is a suite skin change: `Suite.Wear` sizes `SwitchRadius` and `KnobRadius` in PrismLib-suite PrismLib.UI/Toolkit/Suite.cs. It applies to every Prism window: Quartz's new menu, Prism · Settings, and the debug window.
  - Track radius = SwitchHeight/2; knob radius = knob size/2.
  - Update the LayoutProbe and Quartz Suite checks that pin a 2px switch radius.
  - It overrides the spec's "sharp-cornered switch, not a dot" line (user, 2026-11-07): update the spec's component table.

## Second look (same evening), with a screenshot of the Settings page's Menu card

The user's words: "dropdown arrow has no padding towards right, input fields/dropdowns and switches do not align".

Controller findings:
- In the screenshot, the text field ("K") and the dropdown box ("Option") end about 12 px left of the switches' right edge. The dropdown's ▾ sits on the box's right border.
- `Ui.Btn` gives every button `marginRight = Sizes.Gap`. The dropdown's button keeps that margin inside its new cell, so the box ends Gap short of the cell. The arrow is pinned `right = ControlPad` from the cell's edge, which lands it on, or past, the box's border.
- Text fields and other value controls carry their own trailing margins too. A switch has none.
- Fix: zero the trailing margin of every value control in a row's control column, so they all end on the row's right padding. Pin the dropdown arrow `ControlPad` inside the button's border box.
- The check: in a card holding one of each control, every control's `worldBound.xMax` is equal (± 1 px), and the dropdown arrow's right edge sits ≥ `ControlPad` − 1 inside the box's right edge.
