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
	fmt.Println("  Crop Circles - Workshop Icon Swap  v4")
	fmt.Println("==============================================")
	fmt.Println("Watching temp folder:", tmp)
	autoNet := false
	if isWindows() {
		if isAdmin() {
			autoNet = true
			guardNetwork()
			fmt.Println("Running as administrator: the app will turn your internet off and on for you.")
		} else {
			fmt.Print("\nLet the app turn your internet off/on for you? It needs administrator rights. (Y/n): ")
			ans, _ := in.ReadString('\n')
			if a := strings.ToLower(strings.TrimSpace(ans)); a == "" || a == "y" || a == "yes" {
				if relaunchAsAdmin() {
					fmt.Println("Reopening as administrator... (you can close this window)")
					return
				}
				fmt.Println("Couldn't get administrator rights - you'll need to turn the internet off yourself.")
			}
		}
	}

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
		if autoNet {
			fmt.Println("2. Press Enter here: the app turns your internet OFF.")
			fmt.Println("3. Then click Submit / Update in Rust.")
			fmt.Println("4. The app swaps both icons and turns your internet back ON by itself.")
		} else {
			fmt.Println("2. DISCONNECT your internet.")
			fmt.Println("3. Press Enter here, then click Submit / Update in Rust.")
			fmt.Println("4. Wait for 'Both icons replaced', then RECONNECT your internet.")
		}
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

// watch looks anywhere under tmp (4 folders deep, which covers Unity's
// "%TEMP%\Facepunch Studios LTD\Rust\<number>") for icon.png / icon_background.png files written
// after it starts, and overwrites them with img. It also prints every new folder it sees, so a
// failed run shows where Rust actually put its upload.
func watch(tmp string, img []byte, autoNet bool) {
	start := time.Now()
	before := map[string]bool{}
	walk(tmp, 4, func(p string, d os.DirEntry) {
		if d.IsDir() {
			before[p] = true
		}
	})
	fmt.Println("Waiting for Rust to start the upload... (Ctrl+C to cancel)")
	swapped := map[string]bool{}
	reported := map[string]bool{}
	var lastSwap time.Time
	announced := false
	for time.Since(start) < 10*time.Minute {
		walk(tmp, 4, func(p string, d os.DirEntry) {
			if d.IsDir() {
				if !before[p] && !reported[p] {
					reported[p] = true
					fmt.Println("  new folder:", p)
				}
				return
			}
			name := strings.ToLower(d.Name())
			if !targets[name] && !(strings.HasPrefix(name, "icon") && strings.HasSuffix(name, ".png")) {
				return
			}
			info, err := d.Info()
			if err != nil || info.ModTime().Before(start) {
				return
			}
			if !targets[name] {
				if !reported[p] {
					reported[p] = true
					fmt.Println("  icon-like file (not swapped):", p)
				}
				return
			}
			if cur, err := os.ReadFile(p); err == nil && bytes.Equal(cur, img) {
				return
			}
			if err := os.WriteFile(p, img, 0644); err != nil {
				if !reported[p+"!"] {
					reported[p+"!"] = true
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
		if len(swapped) >= 2 && !announced {
			announced = true
			if autoNet {
				fmt.Println("\n>>> Both icons replaced. Turning your internet back ON so the upload can finish. <<<")
				time.Sleep(500 * time.Millisecond)
				networkOn()
			} else {
				fmt.Println("\n>>> Both icons replaced. RECONNECT your internet now so the upload can finish. <<<")
			}
		}
		if len(swapped) > 0 && time.Since(lastSwap) > 20*time.Second {
			fmt.Println("\nDone. Check the item's picture on Steam and copy its Workshop ID")
			fmt.Println("(the number at the end of the page link).")
			return
		}
		time.Sleep(40 * time.Millisecond)
	}
	fmt.Println("\nNo icon files seen. Please send a screenshot of this window so we can see the folders above.")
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
