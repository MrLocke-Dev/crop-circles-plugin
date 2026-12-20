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

var targets = map[string]bool{"icon.png": true, "icon_background.png": true}

func main() {
	in := bufio.NewReader(os.Stdin)
	tmp := os.Getenv("TEMP")
	if tmp == "" {
		tmp = os.TempDir()
	}
	fmt.Println("==============================================")
	fmt.Println("  Crop Circles - Workshop Icon Swap")
	fmt.Println("==============================================")
	fmt.Println("Watching temp folder:", tmp)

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
		fmt.Println("1. In Rust: Workshop > create a new item, name it:", label)
		fmt.Println("2. Press Enter here, THEN click Submit in Rust straight away.")
		fmt.Println("   (Tip: if it fails, disconnect your internet before Submit,")
		fmt.Println("    wait for 'Icon swapped', then reconnect.)")
		in.ReadString('\n')
		watch(tmp, img)
	}
}

// watch looks for folders created in tmp after it starts, and overwrites icon.png and
// icon_background.png inside them with img until the folder goes away or 2 minutes pass.
func watch(tmp string, img []byte) {
	before := map[string]bool{}
	if entries, err := os.ReadDir(tmp); err == nil {
		for _, e := range entries {
			before[e.Name()] = true
		}
	}
	fmt.Println("Waiting for Rust to start the upload... (Ctrl+C to cancel)")
	start := time.Now()
	watching := map[string]time.Time{}
	swapped := map[string]bool{}
	announced := false

	for time.Since(start) < 10*time.Minute {
		if entries, err := os.ReadDir(tmp); err == nil {
			for _, e := range entries {
				if e.IsDir() && !before[e.Name()] {
					p := filepath.Join(tmp, e.Name())
					if _, ok := watching[p]; !ok {
						watching[p] = time.Now()
					}
				}
			}
		}
		for dir, seen := range watching {
			if _, err := os.Stat(dir); err != nil {
				delete(watching, dir)
				if len(swapped) > 0 {
					fmt.Println("\nUpload folder closed: the upload has finished.")
					fmt.Println("Open the item on Steam, check the picture, and copy its Workshop ID")
					fmt.Println("(the number at the end of the page link).")
					return
				}
				continue
			}
			if time.Since(seen) > 2*time.Minute {
				continue
			}
			filepath.WalkDir(dir, func(path string, d os.DirEntry, err error) error {
				if err != nil || d.IsDir() || !targets[strings.ToLower(d.Name())] {
					return nil
				}
				if cur, err := os.ReadFile(path); err == nil && bytes.Equal(cur, img) {
					return nil
				}
				if err := os.WriteFile(path, img, 0644); err == nil {
					if !swapped[path] {
						swapped[path] = true
						fmt.Println("Icon swapped:", path)
					}
				}
				return nil
			})
			if len(swapped) >= 2 && !announced {
				announced = true
				fmt.Println("\nBoth icons replaced. Reconnect your internet now if you disconnected it.")
			}
		}
		time.Sleep(20 * time.Millisecond)
	}
	if len(swapped) == 0 {
		fmt.Println("\nNo upload seen. Pick the strain again and click Submit in Rust right after pressing Enter.")
	} else {
		fmt.Println("\nDone. Check the item's picture on Steam and copy its Workshop ID.")
	}
}
