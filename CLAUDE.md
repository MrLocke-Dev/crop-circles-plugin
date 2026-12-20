# Crop Circles: working rules

## Design and plugin are always in sync

The design canvas (Claude artifact "Crop Circles welcome panel",
https://claude.ai/artifact/Ldnq6CEkVtHtiPyTmxai3J) and this plugin must match at all times.

- A change to the design (layout, sizes, text, colours, pictures) is made in `CropCircles.cs`
  and `images/` in the same change.
- A change to the plugin (UI code, default config text, images) is made on the design canvas
  in the same change.
- Pictures are made once and used by both: the canvas shows the same PNGs as `images/`.
- Canvas text is the plugin's default config text word for word. [BRACKETS] only where the
  plugin fills in a live value (player name, balance, countdown, players online).
- If Rust CUI can't draw something, it comes out of both.
- A change isn't finished until both sides match. Before a release, open every tab on the
  canvas and in game side by side.

## Send the plugin file after every change

After every change to `CropCircles.cs`, send the user the updated file straight away so they can drop it on
their server. Do this every time, without being asked.

## No see-through surfaces

Rust's UI mixes semi-transparent pictures in a different colour space from a web page, so a card that is white at
4% opacity looks dark on the canvas but light grey in game. Every surface PNG (cards, tabs, chips, boxes) is baked
solid: its colour is blended onto the panel background first (`gen/bake_opaque.py` does this). Only the rounded
corners may be transparent. Text and icons keep their own colour.

## No letter spacing on the canvas

Rust's UI has no letter spacing, so the canvas never uses CSS `letter-spacing`.
