// Farbound Manager serves a private session to a local app window. No game
// data leaves the machine. Network requests for missing mods are opt-in.
package main

import (
	"context"
	"crypto/rand"
	"crypto/subtle"
	"embed"
	"encoding/hex"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"net"
	"net/http"
	"os"
	"path/filepath"
	"runtime"
	"strings"
	"sync"
	"time"

	"farbound.local/manager/internal/deploy"
	"farbound.local/manager/internal/host"
)

//go:embed ui bundle/core.zip bundle/full.zip
var assets embed.FS

const build = "0.1.0"

var release = "0.2.0"

func newID() string {
	b := make([]byte, 24)
	if _, err := rand.Read(b); err != nil {
		panic(err)
	}
	return hex.EncodeToString(b)
}

type progress struct {
	Task  string `json:"task"`
	Done  int64  `json:"done"`
	Total int64  `json:"total"`
}

type server struct {
	engine         *deploy.Engine
	file           string
	config         settings
	token, address string
	mu             sync.Mutex // one game operation at a time, including rescans
	activity       sync.Mutex
	step           progress
	touched        time.Time
	stop           chan struct{}
	stopOnce       sync.Once
}

func newServer(file string) (*server, error) {
	core, err := assets.ReadFile("bundle/core.zip")
	if err != nil {
		return nil, err
	}
	full, err := assets.ReadFile("bundle/full.zip")
	if err != nil {
		return nil, err
	}
	engine, err := deploy.New(core, full)
	if err != nil {
		return nil, fmt.Errorf("The bundled Farbound packages could not be read. %w", err)
	}
	s := &server{engine: engine, file: file, stop: make(chan struct{}), token: newID(), touched: time.Now()}
	cfg, err := readSettings(file)
	if err != nil {
		return nil, err
	}
	s.config = cfg
	return s, nil
}

func (s *server) task(text string) func(int64, int64) {
	update := func(done, total int64) {
		s.activity.Lock()
		defer s.activity.Unlock()
		s.step = progress{text, done, total}
		s.touched = time.Now()
	}
	update(0, 0)
	return update
}

func respond(w http.ResponseWriter, v any, e error) {
	w.Header().Set("Content-Type", "application/json; charset=utf-8")
	if e != nil {
		w.WriteHeader(http.StatusBadRequest)
		_ = json.NewEncoder(w).Encode(map[string]string{"error": e.Error()})
		return
	}
	_ = json.NewEncoder(w).Encode(v)
}

func (s *server) handler() http.Handler {
	content, _ := fs.Sub(assets, "ui")
	static := http.FileServer(http.FS(content))
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Security-Policy", "default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'; object-src 'none'; style-src 'self' 'unsafe-inline'; connect-src 'self'; img-src 'self' data:")
		w.Header().Set("Referrer-Policy", "no-referrer")
		w.Header().Set("X-Content-Type-Options", "nosniff")
		w.Header().Set("Cache-Control", "no-store")
		origin := r.Header.Get("Origin")
		if r.Host != s.address || (origin != "" && origin != "http://"+s.address) {
			http.Error(w, "Local window only", http.StatusForbidden)
			return
		}
		if r.URL.Path != "/api" {
			if r.Method != http.MethodGet || strings.HasSuffix(r.URL.Path, "/") && r.URL.Path != "/" {
				http.NotFound(w, r)
				return
			}
			// File extensions can be associated with unsuitable MIME types in
			// the Windows registry. Serve the embedded interface consistently.
			switch filepath.Ext(r.URL.Path) {
			case ".js":
				w.Header().Set("Content-Type", "text/javascript; charset=utf-8")
			case ".css":
				w.Header().Set("Content-Type", "text/css; charset=utf-8")
			case ".svg":
				w.Header().Set("Content-Type", "image/svg+xml")
			}
			static.ServeHTTP(w, r)
			return
		}
		if r.Method != http.MethodPost || r.Header.Get("Content-Type") != "application/json" ||
			subtle.ConstantTimeCompare([]byte(r.Header.Get("X-Farbound-Session")), []byte(s.token)) != 1 {
			http.Error(w, "This session has expired.", http.StatusForbidden)
			return
		}
		var cmd command
		dec := json.NewDecoder(http.MaxBytesReader(w, r.Body, 16384))
		dec.DisallowUnknownFields()
		if err := dec.Decode(&cmd); err != nil || dec.Decode(new(any)) != io.EOF {
			respond(w, nil, errors.New("Invalid request. Reopen the manager."))
			return
		}
		s.activity.Lock()
		s.touched = time.Now()
		step := s.step
		s.activity.Unlock()
		if cmd.Action == "progress" {
			respond(w, step, nil)
			return
		}
		if !s.mu.TryLock() {
			respond(w, nil, errors.New("An operation is in progress. Wait for it to finish."))
			return
		}
		defer s.mu.Unlock()
		defer s.task("")(0, 0)
		result, err := s.execute(cmd)
		respond(w, result, err)
	})
}

func run() error {
	releaseLock, err := host.Acquire()
	if err != nil {
		return err
	}
	defer releaseLock()
	dir, err := os.UserConfigDir()
	if err != nil {
		return err
	}
	path := filepath.Join(dir, "Farbound Manager", "profiles.json")
	headless := runtime.GOOS != "windows" && os.Getenv("FARBOUND_TEST_CONFIG") != ""
	if headless {
		path = os.Getenv("FARBOUND_TEST_CONFIG")
	}
	s, err := newServer(path)
	if err != nil {
		return err
	}
	listener, err := net.Listen("tcp4", "127.0.0.1:0")
	if err != nil {
		return err
	}
	defer listener.Close()
	s.address = listener.Addr().String()
	window := "http://" + s.address + "/#" + s.token
	httpd := &http.Server{Handler: s.handler(), ReadHeaderTimeout: 5 * time.Second, ReadTimeout: 15 * time.Second, IdleTimeout: 45 * time.Second, MaxHeaderBytes: 16384}
	errs := make(chan error, 1)
	go func() { errs <- httpd.Serve(listener) }()
	if headless {
		fmt.Println(window)
	} else if err := host.OpenUI(window); err != nil {
		return err
	}
	ticker := time.NewTicker(15 * time.Second)
	defer ticker.Stop()
	for {
		select {
		case <-s.stop:
			ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
			defer cancel()
			return httpd.Shutdown(ctx)
		case err := <-errs:
			return err
		case <-ticker.C:
			// Browser windows can throttle background timers. A transfer holds
			// the operation lock and is allowed to finish even after a close.
			if s.mu.TryLock() {
				s.activity.Lock()
				idle := time.Since(s.touched)
				s.activity.Unlock()
				if idle > 3*time.Minute {
					s.stopOnce.Do(func() { close(s.stop) })
				}
				s.mu.Unlock()
			}
		}
	}
}

func main() {
	if err := run(); err != nil {
		host.Alert(err.Error())
		os.Exit(1)
	}
}
