// Command art renders the launcher's orbital views from the mod's own maps.
// It runs at packaging time and needs no graphics libraries or network.
package main

import (
	"archive/zip"
	"image"
	"image/color"
	"image/jpeg"
	"image/png"
	"math"
	"math/rand"
	"os"
	"strings"
)

const (
	w    = 2100
	h    = 700
	base = "GameData/Farbound/Systems/PluginData/"
)

type rgb struct{ r, g, b float64 }

func (a rgb) plus(b rgb) rgb           { return rgb{a.r + b.r, a.g + b.g, a.b + b.b} }
func (a rgb) mul(s float64) rgb        { return rgb{a.r * s, a.g * s, a.b * s} }
func (a rgb) mix(b rgb, t float64) rgb { return a.mul(1 - t).plus(b.mul(t)) }
func clamp(s float64) float64          { return math.Max(0, math.Min(1, s)) }
func sat(s float64) uint8              { return uint8(clamp(s/255)*255 + .5) }
func die(e error) {
	if e != nil {
		panic(e)
	}
}

var pack *zip.ReadCloser

func load(name string) image.Image {
	f, e := pack.Open(base + name + ".png")
	die(e)
	defer f.Close()
	im, e := png.Decode(f)
	die(e)
	return im
}
func sample(m image.Image, u, v float64) (rgb, float64) {
	bounds := m.Bounds()
	x, y := (u-math.Floor(u))*float64(bounds.Dx()), clamp(v)*float64(bounds.Dy()-1)
	a, b := int(x), int(y)
	tex := func(i, j int) (rgb, float64) {
		c := color.NRGBAModel.Convert(m.At(i%bounds.Dx(), min(j, bounds.Dy()-1))).(color.NRGBA)
		return rgb{float64(c.R), float64(c.G), float64(c.B)}, float64(c.A) / 255
	}
	f, k := tex(a, b)
	g, l := tex(a+1, b)
	s, p := tex(a, b+1)
	t, q := tex(a+1, b+1)
	x -= float64(a)
	y -= float64(b)
	return f.mix(g, x).mix(s.mix(t, x), y), (k*(1-x)+l*x)*(1-y) + (p*(1-x)+q*x)*y
}

var grit [512 * 512]float64

func noise(x, y float64) float64 {
	a, b := int(math.Floor(x)), int(math.Floor(y))
	x -= float64(a)
	y -= float64(b)
	x *= x * (3 - 2*x)
	y *= y * (3 - 2*y)
	v := func(i, j int) float64 { return grit[i&511+(j&511)*512] }
	return (v(a, b)*(1-x)+v(a+1, b)*x)*(1-y) + (v(a, b+1)*(1-x)+v(a+1, b+1)*x)*y
}
func cloud(x, y float64) float64 {
	f := 0.
	s := .52
	for range 8 {
		f += s * noise(x, y)
		x, y = 1.83*x-.86*y+32, .86*x+1.83*y+2
		s *= .53
	}
	return f
}
func render(name, moon string, x0, y0, r, theta float64, tint rgb) {
	rng := rand.New(rand.NewSource(777))
	for i := range grit {
		grit[i] = rng.Float64()
	}
	sky := make([]rgb, w*h)
	for range 3500 {
		x, y := rng.Intn(w), rng.Intn(h)
		size := math.Pow(rng.Float64(), 10)
		star := rgb{164, 207, 255}.mix(rgb{255, 219, 167}, rng.Float64()*.7).mul(.1 + rng.Float64()*(.4+1.3*size))
		for yy := max(y-6, 0); yy < min(h, y+7); yy++ {
			for xx := max(x-6, 0); xx < min(w, x+7); xx++ {
				d := float64((xx-x)*(xx-x) + (yy-y)*(yy-y))
				i := xx + yy*w
				sky[i] = sky[i].plus(star.mul(math.Exp(-d/(.52+1.26*size)) + .16*size*math.Exp(-d/15)))
			}
		}
	}
	im := image.NewRGBA(image.Rect(0, 0, w, h))
	surface, small := load(name+"_Color"), load(moon+"_Color")
	var ring, clouds image.Image
	if name == "Cairndel" || name == "Pelago" {
		ring = load(name + "_Rings")
	}
	if name == "Nerine" {
		clouds = load("Weather/TradeWinds")
	}
	lit := func(c rgb, m image.Image, x, y, rad float64, satellite bool) rgb {
		d := math.Hypot(x, y)
		dir := clamp(.04 - .8*x - .63*y)
		if d > 1 {
			return c.plus(tint.mul((104*math.Exp((1-d)*68) + 22*math.Exp((1-d)*9)) * dir))
		}
		z := math.Sqrt(1 - d*d)
		xp, yp := .94*x-.341*y, .341*x+.94*y
		u, v := .48+math.Atan2(xp, z)/(2*math.Pi)+theta, .5+math.Asin(yp)/math.Pi
		albedo, _ := sample(m, u, v)
		rough := cloud(300*u, 150*v)
		albedo = albedo.mul(.66 + .58*rough)
		if !satellite && clouds != nil {
			_, a := sample(clouds, u+.15, v)
			wisps := cloud(56*u+2*rough, 40*v)
			a = clamp(a*1.4 + math.Max(0, (wisps-.545)*3.25))
			albedo = albedo.mix(rgb{235, 245, 248}, a)
			albedo = rgb{albedo.r * .78, albedo.g * 1.01, albedo.b * 1.28}
		}
		dot := -.77*x - .55*y - .365*z
		if satellite {
			dot = -.96*x - .36*y - .28*z
		}
		light := math.Pow(clamp(1.36*dot+.04), .67)
		col := rgb{4, 10, 22}.plus(albedo.mul(.047 + light*1.06))
		col = col.plus(tint.mul((155*math.Exp(-z*6) + 57*math.Exp(-z*1.3)) * dir))
		if !satellite && clouds != nil {
			col = col.plus(rgb{70, 121, 158}.mul(math.Exp(-15*math.Pow(dot-.21, 2)) * dir * .52))
		}
		if rad > 100 {
			col = col.plus(rgb{215, 244, 255}.mul(math.Exp(-z*18) * (.35 + .65*dir)))
		}
		return col
	}
	for y := range h {
		for x := range w {
			xf, yf := float64(x)/h, float64(y)/h
			n := cloud(xf*2.8, yf*2.8)
			t := yf + .58*xf - 1.53
			dust := cloud(9*xf, 8*t+4*n)
			c := rgb{5, 10, 22}.plus(rgb{20, 38, 61}.mul(n * n * 1.6))
			band := math.Exp(-3*t*t) * math.Pow(clamp(1.7*(n-.18)+.66*(dust-.45)), 3)
			c = c.plus(rgb{47, 108, 142}.mul(band)).plus(rgb{134, 64, 40}.mul(math.Pow(dust, 4) * band * 2.5))
			c = c.plus(sky[x+y*w])
			px, py := (xf-x0)/r, (yf-y0)/r
			rad := math.Hypot(px, py)
			c = lit(c, surface, px, py, h*r, false)
			if ring != nil {
				rx, ry := px*.969-py*.247, px*.247+py*.969
				rd := math.Hypot(rx, ry/.205)
				if rd >= 1.37 && rd < 2.49 && (rad > 1 || ry > 0) {
					tex, a := sample(ring, (rd-1.37)/1.12, .5)
					c = c.mix(tex.mul(.85-.4*clamp(rx)), clamp(1.34*a))
				}
			}
			mx, my := 1.49, .243
			if ring != nil {
				mx, my = 1.47, .25
			}
			if math.Hypot(xf-mx, yf-my) < .18 {
				c = lit(c, small, (xf-mx)/.071, (yf-my)/.071, 50, true)
			}
			sx, sy := x0-r*.582, y0-r*.813
			dx, dy := xf-sx, yf-sy
			dist := math.Hypot(dx, dy)
			glow := .52*math.Exp(-dist*4.85) + 1.36*math.Exp(-dist*22) + 2.1*math.Exp(-dist*79)
			glow += .23 * math.Exp(-95*math.Abs(dy)-math.Abs(dx)*2.7)
			if rad < 1 {
				glow *= .42 + .58*math.Exp(-40*(1-rad))
			}
			c = c.plus(rgb{255, 168, 89}.mul(glow)).plus(rgb{255, 240, 206}.mul(math.Exp(-dist * 32)))
			c = c.plus(rgb{1, 1, 1}.mul(4*rng.Float64() - 2))
			im.SetRGBA(x, y, color.RGBA{sat(c.r), sat(c.g), sat(c.b), 255})
		}
	}
	out, err := os.Create("ui/media/" + strings.ToLower(name) + ".jpg")
	die(err)
	die(jpeg.Encode(out, im, &jpeg.Options{Quality: 92}))
	die(out.Close())
}
func main() {
	var err error
	pack, err = zip.OpenReader("bundle/full.zip")
	die(err)
	defer pack.Close()
	die(os.MkdirAll("ui/media", 0755))
	render("Nerine", "Spindle", 2.465, 1.195, 1.057, .27, rgb{.23, .79, 1.12})
	render("Cairndel", "Tirin", 2.295, .602, .458, .17, rgb{.58, .79, 1.08})
	render("Mysa", "Tirin", 2.46, 1.10, .979, .52, rgb{1.1, .52, .23})
}
