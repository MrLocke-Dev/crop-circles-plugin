package main

// Turning the network off and on for the upload (Windows only, needs administrator rights).

import (
	"fmt"
	"os"
	"os/exec"
	"os/signal"
	"runtime"
	"strings"
	"sync"
	"syscall"
	"time"
)

var (
	netMu       sync.Mutex
	disabledNet []string // adapters this app turned off, so it only turns those back on
)

func isWindows() bool { return runtime.GOOS == "windows" }

// isAdmin: "net session" only works for administrators.
func isAdmin() bool {
	if !isWindows() {
		return false
	}
	return exec.Command("net", "session").Run() == nil
}

// relaunchAsAdmin restarts this program with the Windows "Run as administrator" prompt.
func relaunchAsAdmin() bool {
	exe, err := os.Executable()
	if err != nil {
		return false
	}
	ps := fmt.Sprintf("Start-Process -FilePath '%s' -Verb RunAs", strings.ReplaceAll(exe, "'", "''"))
	return exec.Command("powershell", "-NoProfile", "-Command", ps).Run() == nil
}

// connectedAdapters lists adapters that are enabled and connected, from "netsh interface show interface".
func connectedAdapters() []string {
	out, err := exec.Command("netsh", "interface", "show", "interface").Output()
	if err != nil {
		return nil
	}
	var names []string
	for _, line := range strings.Split(string(out), "\n") {
		f := strings.Fields(line)
		// columns: Admin State, State, Type, Interface Name (name can have spaces)
		if len(f) >= 4 && strings.EqualFold(f[0], "Enabled") && strings.EqualFold(f[1], "Connected") {
			names = append(names, strings.Join(f[3:], " "))
		}
	}
	return names
}

func setAdapter(name string, enabled bool) error {
	state := "disabled"
	if enabled {
		state = "enabled"
	}
	return exec.Command("netsh", "interface", "set", "interface", "name="+name, "admin="+state).Run()
}

// networkOff turns off every connected adapter and remembers which ones.
func networkOff() bool {
	netMu.Lock()
	defer netMu.Unlock()
	for _, n := range connectedAdapters() {
		if err := setAdapter(n, false); err == nil {
			disabledNet = append(disabledNet, n)
			fmt.Println("  internet OFF:", n)
		} else {
			fmt.Println("  couldn't turn off", n, "-", err)
		}
	}
	return len(disabledNet) > 0
}

// networkOn turns back on only the adapters this app turned off. Safe to call more than once.
func networkOn() {
	netMu.Lock()
	defer netMu.Unlock()
	for _, n := range disabledNet {
		if err := setAdapter(n, true); err == nil {
			fmt.Println("  internet ON:", n)
		} else {
			fmt.Printf("  couldn't turn %s back on (%v). Turn it on in Windows network settings.\n", n, err)
		}
	}
	disabledNet = nil
}

// guardNetwork makes sure the internet comes back if the app is closed or Ctrl+C is pressed.
func guardNetwork() {
	c := make(chan os.Signal, 1)
	signal.Notify(c, os.Interrupt, syscall.SIGTERM)
	go func() {
		<-c
		networkOn()
		os.Exit(0)
	}()
}

// networkOnAfter is the safety net: the internet comes back after d no matter what.
func networkOnAfter(d time.Duration) *time.Timer {
	return time.AfterFunc(d, func() {
		fmt.Println("\n  Safety: turning the internet back on.")
		networkOn()
	})
}
