// Farbound's numerical surface model. Only build.py consumes the raw channels.
// Sample on a sphere so both sides of the longitude seam use the same field.
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#ifdef _WIN32
#include <fcntl.h>
#include <io.h>
#endif

#define PI 3.14159265358979323846
enum { W = 1024, H = W/2, N = W*H };
typedef struct { double x, y, z; } Vec;
typedef struct { double height; Vec rgb; int biome; } Sample;
// Index is part of the terrain seed. Append new worlds after existing entries.
typedef enum { SILEX, NERINE, SPINDLE, ORISCA, RAVEL, KEST, PELAGO,
               FERRUNE, CAIRNDEL, MYSA, TIRIN, WORLD_COUNT } World;
static const char *names[] = {"Silex","Nerine","Spindle","Orisca","Ravel","Kest","Pelago",
                              "Ferrune","Cairndel","Mysa","Tirin"};
static const uint8_t palette[][3] = {
    {14, 38, 77}, {41, 155, 162}, {213, 169, 90}, {166, 71, 49}, {230, 238, 249},
    {242, 91, 206}
};
static uint8_t color[N][3], biome[N][3], height[N], normal[N][4];
static double surface[N];

static double unit(double a) { return fmin(1, fmax(0, a)); }
static uint8_t byte(double a) { return (uint8_t)floor(unit(a)*255+.5); }
static double square(double x) { return x*x; }
static double fade(double x) { return x*x*(3-2*x); }
static double ramp(double a, double b, double x) { return fade(unit((x-a)/(b-a))); }
static double bell(double t, double w) { return exp(-square(t/w)); }
static double mix(double a, double b, double t) { return a + t*(b-a); }
static Vec v(double x, double y, double z) { Vec p = {x,y,z}; return p; }
static Vec scale(Vec p, double k) { return v(k*p.x, k*p.y, k*p.z); }
static Vec blend(Vec a, Vec b, double t) {
    return v(mix(a.x,b.x,t), mix(a.y,b.y,t), mix(a.z,b.z,t));
}
static Vec sphere(double lon, double lat) {
    return v(cos(lon)*cos(lat), sin(lat), sin(lon)*cos(lat));
}
static double chord(Vec p, Vec q) {
    return sqrt(square(p.x-q.x)+square(p.y-q.y)+square(p.z-q.z));
}

// Integer hash and smooth value noise. All integer overflow is unsigned.
static double hash(int x, int y, int z, uint32_t seed) {
    uint32_t h = (uint32_t)x*0xa24baed5u ^ (uint32_t)y*0x9fb21c65u
               ^ (uint32_t)z*0x94d049bbu ^ seed*0x9e3779b9u;
    h ^= h >> 16; h *= 0x7feb352du; h ^= h >> 15; h *= 0x846ca68bu; h ^= h >> 16;
    return (h/2147483648.0)-1;
}
static double noise(Vec p, double frequency, uint32_t seed) {
    p = scale(p,frequency);
    int x = (int)floor(p.x), y = (int)floor(p.y), z = (int)floor(p.z);
    double a = fade(p.x-x), b = fade(p.y-y), c = fade(p.z-z);
    double line[4];
    for(int n=0;n<4;n++) {
        int j=y+(n&1), k=z+(n>>1);
        line[n]=mix(hash(x,j,k,seed),hash(x+1,j,k,seed),a);
    }
    return mix(mix(line[0],line[1],b),mix(line[2],line[3],b),c);
}
static double fractal(Vec p, double f, uint32_t seed, int layers) {
    double t=0, amp=0.62;
    for(int i=0;i<layers;i++,amp*=0.52,f*=2.07) t+=amp*noise(p,f,seed+i);
    return t;
}

// One localized geological target on each solid world. The same sampler drives
// relief, visible mineral deposits and the footprint used by stock experiments.
static void landmark(World world, Vec p, double detail, Sample *s) {
    static const int centers[][2] = {
        {24,-28}, {-38,17}, {107,22}, {-68,-28}, {-23,-43}, {-128,27}, {0,0},
        {56,18}, {-66,-35}, {117,-12}, {-134,24}
    };
    if(world == PELAGO) return;
    double lon=centers[world][0]*PI/180, lat=centers[world][1]*PI/180;
    double r=chord(p,sphere(lon,lat))/.105;
    if(r>=1) return;
    double u=(p.z*cos(lon)-p.x*sin(lon))/.105;
    double w=(p.y*cos(lat)-(p.z*sin(lon)+p.x*cos(lon))*sin(lat))/.105;
    double grain=.035*detail, depth=.5, mask=ramp(1,.8,r);
    Vec mineral=v(245,224,188);
    switch(world) {
    case SILEX: {
        double pit=fmin(hypot(u,w-.343),hypot(fabs(u)-.33,w+.217))+grain;
        depth=.52+.16*bell(pit-.24,.072)-.22*bell(pit,.15);
        mineral=blend(v(81,50,44),v(242,205,123),ramp(.31,.69,depth));
        break;
    }
    case NERINE: {
        double arc=bell(r-.56+grain,.23)*ramp(.53,.06,u);
        depth=.37+.30*arc;
        mask=ramp(1,.90,r);
        mineral=blend(v(20,90,126),v(86,219,193),ramp(.37,.5,depth));
        if(depth>=.5) mineral=blend(v(245,206,133),v(71,129,107),ramp(.55,.65,depth));
        break;
    }
    case SPINDLE: {
        double n=unit(1-r/.88+grain)*9;
        depth=.19+.032*(floor(n)+ramp(.72,1,n-floor(n)));
        mineral=blend(v(228,184,110),v(142,88,60),ramp(.64,.87,n-floor(n)));
        break;
    }
    case ORISCA: {
        double rim=bell(r-.68+grain,.11);
        depth=.24+.22*rim+.015*detail;
        mineral=blend(v(246,227,212),v(124,67,55),rim);
        break;
    }
    case RAVEL: {
        double ray=bell(sin(3*atan2(w,u)+.13*detail),.215);
        depth=.4+.18*bell(r-.3,.09)+.11*ray-.15*bell(r,.19);
        mineral=blend(v(78,113,150),v(235,255,255),fmax(ray,bell(r-.3,.09)));
        break;
    }
    case KEST: {
        double peak=bell(hypot(fabs(u)-.30,w)+grain,.25);
        depth=.34+.42*peak;
        mineral=blend(v(64,46,47),v(238,165,107),peak);
        break;
    }
    case FERRUNE: {
        double shelf=unit(.5+.56*w+.09*u+grain)*5;
        double edge=ramp(.65,.98,shelf-floor(shelf));
        depth=.19+.095*(floor(shelf)+edge);
        mineral=blend(v(113,50,47),v(255,193,87),.22+.78*bell(edge-.5,.38));
        break;
    }
    case CAIRNDEL: {
        double fan=ramp(.83,.56,fabs(u)-w*.59)*ramp(-.92,-.66,w);
        double flutes=bell(sin(12*atan2(u,.94+w)+grain),.32)*fan;
        depth=.31+.21*fan*(1-w)-.09*flutes;
        mineral=blend(v(86,74,85),v(212,242,233),fan-.58*flutes);
        break;
    }
    case MYSA: {
        double slip=.21*ramp(-.07,.07,u);
        double cord=bell(sin(11*(w+slip)+grain),.42);
        double gap=bell(u,.066);
        depth=.36+.16*cord-.18*gap;
        mineral=blend(v(98,47,42),v(241,205,130),cord*(1-gap));
        break;
    }
    case TIRIN: {
        double arch=bell(hypot(.8*fabs(u)-.34,w)+grain-.24,.078);
        double cut=bell(w+.092*sin(u*7),.084);
        depth=.35+.28*arch-.17*cut;
        mineral=blend(v(77,142,181),v(249,247,237),arch);
        break;
    }
    default: return;
    }
    s->height=mix(s->height,depth,mask);
    s->rgb=blend(s->rgb,scale(mineral,1+.10*detail),mask);
    if(world==NERINE && s->height<.5) s->biome=s->height<.446 ? 0 : 1;
    else if(mask>.5 || (world==NERINE && s->biome<2)) s->biome=5;
}

// The features are in normalized height space. The physical scales live in cfg.
static Sample sample(World world, Vec p) {
    uint32_t seed=1103+211*world;
    double base=fractal(p,2.35,seed,7), twist=fractal(p,4.8,seed+31,6);
    double detail=fractal(p,18,seed+88,5), grit=fractal(p,95,seed+12,3);
    double lat=fabs(p.y), h=0;
    Vec c=v(0,0,0);
    int b=0;
    switch(world) {
    case SILEX: {
        // A dark impact flood with a broken ring and a second younger scar.
        double d=chord(p,sphere(-.63,.24))+.055*twist;
        double lake=ramp(.53,.43,d);
        double peak=bell(d-.54,.055);
        double scar=bell(p.x+.22*p.y+.08*base,.025);
        h=mix(.46+.39*base+.08*detail,.105+.026*detail,lake)
          +(.32+.15*twist)*peak-.105*scar;
        c=blend(v(108,57,45),v(211,135,85),ramp(.12,.72,h+.14*twist));
        c=blend(c,v(43,43,56),fmax(lake,scar*.8));
        c=blend(c,v(242,200,147),ramp(.58,.85,h));
        b=lake>.5 ? 0 : peak>.55 ? 3 : scar>.4 ? 1 : h>.60 ? 4 : 2;
        break;
    }
    case NERINE: {
        // Sea level is exactly 0.5. Branching island chains surround low shelves.
        double crag=1-fabs(2*twist);
        h=.452+.43*base+.065*detail+fmax(0,crag)*ramp(-.12,.32,base)*.14;
        c=blend(v(11,38,75),v(20,141,153),ramp(.12,.49,h));
        c=blend(c,v(101,211,198),ramp(.465,.495,h));
        if(h>=.5) {
            c=blend(v(237,201,138),v(94,145,110),ramp(.506,.56,h));
            c=blend(c,v(81,72,70),ramp(.56,.72,h+.09*twist));
            c=blend(c,v(240,238,218),ramp(.77,.86,h+.04*detail));
            c=blend(c,v(224,234,237),ramp(.865,.97,lat+.05*twist));
        }
        b=h<.446 ? 0 : h<.5 ? 1 : lat>.92 ? 4 : h<.56 ? 2 : 3;
        break;
    }
    case SPINDLE: {
        double equator=p.y+.055*base;
        double ridge=bell(equator,.12);
        double shelf=ramp(.18,.25,lat)*ramp(-.16,.02,twist);
        h=mix(.37+.30*base+.16*twist,.19+.018*detail,shelf)
          +ridge*(.39+.24*twist)+.025*detail;
        c=blend(v(98,110,121),v(213,184,125),ramp(.20,.63,h+.14*detail));
        c=blend(c,v(248,222,163),ridge);
        c=blend(c,v(200,208,209),shelf);
        b=lat>.89 ? 4 : ridge>.45 ? 3 : shelf>.8 ? 0 : h<.38 ? 1 : 2;
        break;
    }
    case ORISCA: {
        double rift=fabs(p.z+.22*p.x+.14*twist);
        double ice=ramp(.75,.92,lat+.09*base+.06*detail);
        h=.52+.38*base+.11*detail-.31*bell(rift,.06)+.11*bell(rift-.12,.055)+ice*.07;
        c=blend(v(61,55,80),v(174,106,104),ramp(.10,.49,h));
        c=blend(c,v(237,194,134),ramp(.49,.74,h+.11*twist));
        c=blend(c,v(210,228,233),ice);
        b=ice>.49 ? 4 : rift<.061 ? 0 : rift<.154 ? 3 : h<.47 ? 1 : 2;
        break;
    }
    case RAVEL: {
        // Parallel fractures cut through folded, bright ice floes.
        double f=p.y+.23*p.z+.09*base+.035*detail;
        double cracks=bell(sin(f*17),.18);
        double seam=bell(p.x-.3*p.z+.08*twist,.055);
        h=.40+.27*base+.13*twist+.23*seam-.115*cracks+.03*detail;
        c=blend(v(67,90,145),v(218,237,247),ramp(.18,.57,h+.115*detail));
        c=blend(c,v(48,71,93),cracks*.91);
        c=blend(c,v(183,135,166),seam*.75);
        b=seam>.55 ? 3 : cracks>.32 ? 0 : lat>.88 ? 4 : h<.42 ? 1 : 2;
        break;
    }
    case KEST: {
        // Multiple overlaid bowls. Chord tests keep the cost bounded at the poles.
        double rim=0, floorDepth=0;
        h=.43+.32*base+.115*twist+.06*detail+.055*(p.x*p.x-p.z*p.z);
        for(int k=0;k<45;k++) {
            double t=(k+.5)/45, size=.076+.31*square(1-t)*(.64+.36*cos(k*4.1));
            Vec center=sphere(k*2.39996, asin(hash(k,1,2,seed)));
            double d=chord(p,center)/size;
            if(d>1.4) continue;
            d+=.065*detail;
            double edge=bell(d-1,.135), bowl=ramp(1,.52,d);
            rim=fmax(rim,edge);
            floorDepth=fmax(floorDepth,bowl);
            h+=(.095*edge-.165*bowl)*sqrt(size*3.4);
        }
        c=blend(v(68,58,64),v(171,157,145),ramp(.1,.65,h+.11*detail));
        c=blend(c,v(230,217,193),rim*.73);
        b=rim>.58 ? 4 : floorDepth>.64 ? 0 : h<.37 ? 1 : h<.545 ? 2 : 3;
        break;
    }
    case PELAGO: {
        double f=p.y+.018*twist+.009*detail+.004*grit;
        double bands=.23*sin(15*f)+.16*sin(33*f)+.06*cos(91*f)+.09*base;
        c=blend(v(21,55,91),v(95,193,186),ramp(-.32,.22,bands));
        c=blend(c,v(225,228,203),ramp(.09,.42,bands+.035*detail));
        c=blend(c,v(255,192,111),.82*bell(f+.161,.022));
        double eye=hypot(p.y+.29,.46*p.z)+.015*twist;
        if(p.x>.4) {
            c=blend(c,v(253,220,165),.89*bell(eye-.062,.014));
            c=blend(c,v(15,54,82),ramp(.062,.019,eye));
        }
        break;
    }
    case FERRUNE: {
        // Disrupted metal plates separated by sulfide-rich cracks.
        double seam=bell(twist+.028*detail,.047);
        double flood=ramp(-.09,-.29,base+.05*detail);
        double knoll=bell(fabs(twist)-.13,.058)*(1-flood);
        h=mix(.44+.39*base+.085*detail+.14*knoll,.17+.024*detail,flood)-.137*seam;
        c=blend(v(69,39,49),v(198,107,66),ramp(.18,.63,h+.14*twist));
        c=blend(c,v(217,189,150),ramp(.57,.74,h));
        c=blend(c,v(255,177,65),seam);
        b=seam>.56 ? 1 : flood>.57 ? 0 : knoll>.55 ? 3 : h>.59 ? 4 : 2;
        break;
    }
    case CAIRNDEL: {
        // Multiple scarp fronts encircle a heavy central uplift.
        double r=chord(p,sphere(1.2,.67))+.066*twist;
        double cliffs=bell(r-.69,.052)+.8*bell(r-.96,.037)+.68*bell(r-1.32,.04);
        double core=bell(r,.27);
        h=.43+.42*base+.08*detail+.26*cliffs+.34*core-.19*bell(r-.45,.16);
        c=blend(v(47,50,64),v(157,117,100),ramp(.15,.55,h+.115*twist));
        c=blend(c,v(233,218,191),ramp(.51,.8,h));
        c=blend(c,v(148,192,192),cliffs*.86);
        b=core>.45 ? 4 : cliffs>.41 ? 3 : r<.64 ? 0 : h<.34 ? 1 : 2;
        break;
    }
    case MYSA: {
        // Buckled sandstone with two faults offsetting the exposed folds.
        double strike=p.z+.42*p.x+.054*twist;
        double slip=.103*ramp(-.04,.04,strike)-.15*ramp(.31,.38,strike);
        double crack=bell(strike,.025)+bell(strike-.345,.027);
        double f=p.y+.31*p.z*p.z+.09*base+slip;
        double ribs=bell(sin(f*32),.45);
        h=.41+.32*base+.17*ribs-.18*crack+.06*detail;
        c=blend(v(89,41,42),v(213,126,81),ramp(.16,.55,h+.12*twist));
        c=blend(c,v(241,193,115),.87*ribs);
        c=blend(c,v(65,43,55),crack);
        b=crack>.43 ? 0 : lat>.88 ? 4 : ribs>.56 ? 3 : h<.385 ? 1 : 2;
        break;
    }
    case TIRIN: {
        // A blue equatorial sea of compacted snow pierced by isolated domes.
        double sea=ramp(.52,.18,lat+.34*base);
        double dome=ramp(.12,.39,twist+.15*detail);
        double shear=bell(p.x-.32*p.z+.15*base,.043);
        h=mix(.48+.34*base+.033*detail,.205+.026*detail,sea)+.225*dome-.124*shear;
        c=blend(v(41,76,115),v(151,192,213),ramp(.11,.45,h+.06*detail));
        c=blend(c,v(233,246,241),fmax(dome,ramp(.37,.68,h)));
        c=blend(c,v(66,55,100),shear);
        b=shear>.54 ? 1 : dome>.58 ? 3 : sea>.61 ? 0 : lat>.79 ? 4 : 2;
        break;
    }
    default: break;
    }
    Sample s={unit(h),scale(c,1+.128*detail+.116*grit),b};
    landmark(world,p,detail,&s);
    return s;
}

static int dump(const void *data, size_t size) {
    return fwrite(data,1,size,stdout)==size;
}
// EVE Redux uses RGBA for coverage. Shared detail and distortion maps tile in
// both directions, while each global layer wraps around its own rotation axis.
static int weather(void) {
    for(int layer=0;layer<6;layer++) {
        for(int y=0;y<H;y++) {
            double lat=PI*(.5-y/(H-1.0));
            for(int x=0;x<W;x++) {
                double lon=PI*(2*(x+.5)/W-1);
                uint8_t *pixel=normal[y*W+x];
                if(layer>=4) {
                    double radius=2+.55*cos(2*lat);
                    Vec q=v(radius*cos(lon),radius*sin(lon),.55*sin(2*lat));
                    double d=fractal(q,5,173,6), t=fractal(q,7,293,5);
                    if(layer==4) {
                        pixel[0]=pixel[1]=pixel[2]=byte(.88+.20*d);
                        pixel[3]=byte(.70+.49*d+.2*t);
                    } else {
                        pixel[0]=byte(.5+.55*d); pixel[1]=byte(.5+.55*t);
                        pixel[2]=128; pixel[3]=255;
                    }
                    continue;
                }
                Vec p=sphere(lon,lat);
                double drift=fractal(p,3,391+layer,5), g=fractal(p,19,911+layer,5);
                double swirl=1.48*exp(-12*square(chord(p,sphere(-1.6,.34))))
                            -1.1*exp(-8*square(chord(p,sphere(1.05,-.42))));
                double u=lon+.25*drift+.025*g+.16*sin(9*lat)+swirl;
                Vec q=sphere(u,lat+.095*cos(lat)*(drift+.4*g));
                double field=fractal(q,4.8,1841+layer,7), coverage;
                switch(layer) {
                case 0:
                    coverage=ramp(.035,.48,field+.19*g+.05*sin(12*lat));
                    break;
                case 1:
                    coverage=ramp(.36,.87,.48*sin(33*p.y+5*drift+2*g)+field);
                    break;
                case 2:
                    coverage=ramp(.06,.65,.42*drift+field+.10*g)*bell(p.y,.72);
                    break;
                default:
                    coverage=ramp(.2,.82,.52*sin(54*q.y+1.9*g)+.23*cos(21*p.y)+field);
                    break;
                }
                pixel[0]=pixel[1]=pixel[2]=byte(.93+.14*g);
                pixel[3]=byte(coverage);
            }
        }
        if(!dump(normal,sizeof normal)) return 0;
    }
    return 1;
}

static int rings(void) {
    uint8_t profile[W][4];
    for(int i=0;i<W;i++) {
        double r=(i+.5)/W;
        double dust=ramp(0,.12,r)*ramp(1,.92,r)*(.58+.26*sin(r*24)+.106*cos(r*63));
        dust*=1-.97*bell(r-.645,.028);
        dust*=1-.89*bell(r-.307,.013);
        dust*=.93+.07*cos(r*865)+.11*hash(i,0,0,11);
        profile[i][0]=230;
        profile[i][1]=byte(.76+.095*sin(r*7.7));
        profile[i][2]=byte(.63+.158*sin(r*7.7));
        profile[i][3]=byte(dust);
    }
    return dump(profile,sizeof profile);
}
static int cairndel_rings(void) {
    uint8_t profile[W][4];
    for(int i=0;i<W;i++) {
        double r=(i+.5)/W;
        // A blue inner ring, a broken outer comb and one bright narrow arc.
        double comb=.62+.26*cos(r*87)+.09*sin(r*283);
        double dust=.71*bell(r-.193,.117)+comb*bell(r-.686,.168)+.85*bell(r-.939,.011);
        dust*=ramp(0,.07,r)*ramp(1,.96,r)*(1-.89*bell(r-.73,.011));
        dust*=.97+.083*hash(i,0,0,101);
        profile[i][0]=byte(.585+.38*r);
        profile[i][1]=byte(.735+.18*r);
        profile[i][2]=byte(.924-.15*r);
        profile[i][3]=byte(dust);
    }
    return dump(profile,sizeof profile);
}
int main(int argc,char **argv) {
#ifdef _WIN32
    _setmode(_fileno(stdout), _O_BINARY);
#endif
    if(argc!=2) return 2;
    if(!strcmp(argv[1],"Rings")) return rings() ? 0 : 1;
    if(!strcmp(argv[1],"CairndelRings")) return cairndel_rings() ? 0 : 1;
    if(!strcmp(argv[1],"Weather")) return weather() ? 0 : 1;
    int i=0;
    while(i<WORLD_COUNT && strcmp(argv[1],names[i])) i++;
    if(i==WORLD_COUNT) return 2;
    World world=(World)i;
    for(int y=0;y<H;y++) {
        double lat=PI*(.5-y/(H-1.0));
        for(int x=0;x<W;x++) {
            int n=y*W+x;
            Sample s=sample(world,sphere(PI*(2*(x+.5)/W-1),lat));
            color[n][0]=byte(s.rgb.x/255);
            color[n][1]=byte(s.rgb.y/255);
            color[n][2]=byte(s.rgb.z/255);
            height[n]=byte(s.height);
            surface[n]=(world==NERINE ? fmax(.5,s.height) : s.height);
            memcpy(biome[n],palette[s.biome],3);
        }
    }
    // Tangent-space gradients, packed X in alpha and Y in green (Unity DXT5nm).
    for(int y=0;y<H;y++) {
        double stretch=fmax(.02,sin(PI*y/(H-1.0)));
        for(int x=0;x<W;x++) {
            int n=y*W+x;
            double du=(surface[y*W+(x+1)%W]-surface[y*W+(x+W-1)%W])/stretch;
            double dv=surface[n+(y+1<H?W:0)]-surface[n-(y>0?W:0)];
            double k=1/sqrt(.028+du*du+dv*dv);
            normal[n][0]=255; normal[n][1]=byte(.5+.5*dv*k);
            normal[n][2]=255; normal[n][3]=byte(.5-.5*du*k);
        }
    }
    if(!dump(color,sizeof color)||!dump(normal,sizeof normal)) return 1;
    if(world==PELAGO) return 0;
    return dump(height,sizeof height)&&dump(biome,sizeof biome) ? 0 : 1;
}
