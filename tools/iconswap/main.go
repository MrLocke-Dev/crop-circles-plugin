// Crop Circles Icon Swap
// Puts a Crop Circles strain picture on a Rust Workshop item while it uploads.
// Rust writes the item's icon.png / icon_background.png into a new folder in %TEMP% during "submit";
// this program watches for that folder and overwrites those two files with the chosen picture.
package main

import (
	"bufio"
	"bytes"
	"embed"
	"fmt"
	"os"
	"path/filepath"
	"strconv"
	"strings"
	"time"
)

//go:embed icons/*.png
var icons embed.FS

type strain struct{ file, name string }

var strains = []strain{
	{"og_kush.png", "OG Kush Clone"},
	{"blue_dream.png", "Blue Dream Clone"},
	{"purple_haze.png", "Purple Haze Clone"},
	{"northern_lights.png", "Northern Lights Clone"},
	{"sour_diesel.png", "Sour Diesel Clone"},
	{"white_widow.png", "White Widow Clone"},
	{"home_grown.png", "Home Grown Clone"},
}

// Rust's Workshop upload folder (%TEMP%\tmpXXXX.tmp) holds icon.png (the in-game inventory icon),
// workshop_icon.png (the Steam page picture) and manifest.txt. Older Rust versions used icon_background.png.
var targets = map[string]bool{"icon.png": true, "workshop_icon.png": true, "icon_background.png": true}

func main() {
	in := bufio.NewReader(os.Stdin)
	tmp := os.Getenv("TEMP")
	if tmp == "" {
		tmp = os.TempDir()
	}
	fmt.Println("==============================================")
	fmt.Println("  Crop Circles - Workshop Icon Swap  v5")
	fmt.Println("==============================================")
	fmt.Println("Watching temp folder:", tmp)
	autoNet := false // turning the internet off makes Steam cancel the upload, so the app never does it now

	for {
		fmt.Println()
		for i, s := range strains {
			fmt.Printf("  %d) %s\n", i+1, s.name)
		}
		fmt.Println("  Q) Quit")
		fmt.Print("\nPick a strain (or drag your own .png here and press Enter): ")
		line, err := in.ReadString('\n')
		if err != nil {
			return
		}
		line = strings.Trim(strings.TrimSpace(line), "\"")
		if strings.EqualFold(line, "q") {
			return
		}
		var img []byte
		var label string
		if n, err := strconv.Atoi(line); err == nil && n >= 1 && n <= len(strains) {
			img, _ = icons.ReadFile("icons/" + strains[n-1].file)
			label = strains[n-1].name
		} else if strings.HasSuffix(strings.ToLower(line), ".png") {
			if img, err = os.ReadFile(line); err != nil {
				fmt.Println("Couldn't read that file:", err)
				continue
			}
			label = filepath.Base(line)
		} else {
			fmt.Println("Type a number from the list.")
			continue
		}

		fmt.Printf("\nReady with: %s\n\n", label)
		fmt.Println("1. In Rust: open the Workshop editor with your item (new, or your existing one to Update).")
		fmt.Println("   Name for a new item:", label)
		fmt.Println("2. Keep your internet ON.")
		fmt.Println("3. Press Enter here, then click Submit / Update in Rust.")
		fmt.Println("4. The app swaps both icons in a split second. Let the upload finish.")
		in.ReadString('\n')
		var safety *time.Timer
		if autoNet && networkOff() {
			safety = networkOnAfter(90 * time.Second)
			fmt.Println("Internet is OFF. Click Submit / Update in Rust now.")
		}
		watch(tmp, img, autoNet)
		if safety != nil {
			safety.Stop()
		}
		networkOn()
	}
}

// watch looks for Rust's upload folder: a new folder directly in tmp (e.g. tmp4325ffc0.tmp) or under
// tmp\Facepunch Studios LTD\Rust. As soon as icon.png / workshop_icon.png appear in it, they are overwritten
// with img. It checks every 5 ms, so the pictures are swapped before Steam reads them.
func watch(tmp string, img []byte, autoNet bool) {
	roots := []string{tmp, filepath.Join(tmp, "Facepunch Studios LTD", "Rust")}
	before := map[string]bool{}
	for _, r := range roots {
		if entries, err := os.ReadDir(r); err == nil {
			for _, e := range entries {
				before[filepath.Join(r, e.Name())] = true
			}
		}
	}
	fmt.Println("Waiting for Rust to start the upload... (Ctrl+C to cancel)")
	start := time.Now()
	watching := map[string]bool{}
	swapped := map[string]bool{}
	reported := map[string]bool{}
	var lastSwap time.Time
	announced := false
	for time.Since(start) < 10*time.Minute {
		for _, r := range roots {
			entries, err := os.ReadDir(r)
			if err != nil {
				continue
			}
			for _, e := range entries {
				p := filepath.Join(r, e.Name())
				if e.IsDir() && !before[p] && !watching[p] {
					watching[p] = true
					fmt.Println("  new folder:", p)
				}
			}
		}
		for dir := range watching {
			walk(dir, 2, func(p string, d os.DirEntry) {
				if d.IsDir() || !targets[strings.ToLower(d.Name())] {
					return
				}
				if cur, err := os.ReadFile(p); err == nil && bytes.Equal(cur, img) {
					return
				}
				if err := os.WriteFile(p, img, 0644); err != nil {
					if !reported[p] {
						reported[p] = true
						fmt.Println("  couldn't write", p, "-", err)
					}
					return
				}
				lastSwap = time.Now()
				if !swapped[p] {
					swapped[p] = true
					fmt.Println("Icon swapped:", p)
				}
			})
		}
		if len(swapped) >= 2 && !announced {
			announced = true
			fmt.Println("\n>>> Both icons replaced. Let the upload finish in Rust. <<<")
		}
		if len(swapped) > 0 && time.Since(lastSwap) > 20*time.Second {
			fmt.Println("\nDone. Check the item's picture on Steam and copy its Workshop ID")
			fmt.Println("(the number at the end of the page link).")
			return
		}
		time.Sleep(5 * time.Millisecond)
	}
	fmt.Println("\nNo upload seen. Please send a screenshot of this window.")
}

// walk visits files and folders under root, up to depth levels down.
func walk(root string, depth int, fn func(string, os.DirEntry)) {
	if depth == 0 {
		return
	}
	entries, err := os.ReadDir(root)
	if err != nil {
		return
	}
	for _, e := range entries {
		p := filepath.Join(root, e.Name())
		fn(p, e)
		if e.IsDir() {
			walk(p, depth-1, fn)
		}
	}
}
