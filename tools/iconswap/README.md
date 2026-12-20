# Crop Circles Icon Swap (Windows)

Puts a Crop Circles strain picture on a Rust Workshop item while it uploads, so clones can show it
as their inventory icon. All seven icons from `workshop/` are built in.

1. Run `Crop Circles Icon Swap.exe` and pick a strain (or drag in your own 512x512 PNG).
2. In Rust: Workshop, create a new item, give it the name the program shows.
3. Press Enter in the program, then click Submit in Rust straight away.
4. The program swaps `icon.png` and `icon_background.png` in Rust's upload folder in %TEMP%.
5. Copy the Workshop ID from the item's Steam page into the strain's "Clone item skin id".

Build: `GOOS=windows GOARCH=amd64 CGO_ENABLED=0 go build -ldflags "-s -w" -o "Crop Circles Icon Swap.exe" .`
(the icons must be copied into `icons/` first).
