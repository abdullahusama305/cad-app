using System.Collections.Immutable;
using System.Globalization;
using System.Security;
using System.Text;

namespace JoistDetailer.Core;

public enum SectionInk { Support, Member, Dimension, Centerline, Girder, ColumnWeb, Text }
public sealed record SectionStroke(string Role,SectionInk Ink,ImmutableArray<(decimal X,decimal Y)> Points,bool Dashed=false);
public sealed record SectionCaption(string Text,decimal X,decimal Y,decimal Size,SectionInk Ink,bool Centered=false);
public sealed record SectionIllustration(string Code,ImmutableArray<SectionStroke> Strokes,ImmutableArray<SectionCaption> Captions);

/// <summary>Unitless gallery artwork traced from S2V19/S2V22. These paths are picture-selection
/// aids, not fabrication geometry or rules. No load, seat size or material thickness is implied.</summary>
public static class SectionIllustrations
{
    public const decimal Width=264,Height=166;
    public const string Background="#d5d2ca";
    public static string Color(SectionInk ink)=>ink switch
    {SectionInk.Member=>"#b36f69",SectionInk.Dimension=>"#6764b8",SectionInk.Centerline=>"#77756e",SectionInk.Girder=>"#c0b258",SectionInk.ColumnWeb=>"#5c9970",SectionInk.Text=>"#191919",_=>"#55544e"};
    private static readonly Lazy<ImmutableDictionary<string,SectionIllustration>> Pictures=new(()=>SmartSections.Conditions.ToImmutableDictionary(c=>c.Code,Build));
    public static SectionIllustration For(string code)=>Pictures.Value.TryGetValue(code,out var p)?p:throw new ArgumentException("Choose a supported section picture.");
    private static SectionIllustration Build(SmartSectionCondition c)
    {
        var strokes=ImmutableArray.CreateBuilder<SectionStroke>();var labels=ImmutableArray.CreateBuilder<SectionCaption>();
        void Path(string role,SectionInk ink,params (decimal X,decimal Y)[] points)=>strokes.Add(new(role,ink,[..points]));
        void L(string role,SectionInk ink,decimal x,decimal y,decimal a,decimal b)=>Path(role,ink,(x,y),(a,b));
        void T(string text,decimal x,decimal y,decimal size=8,SectionInk ink=SectionInk.Dimension,bool centered=false)=>labels.Add(new(text,x,y,size,ink,centered));
        void Center(decimal x,decimal y=20,decimal bottom=154){strokes.Add(new("centerline",SectionInk.Centerline,[(x,y),(x,bottom)],true));T("℄",x,8,10,SectionInk.Support,true);}
        void Break(decimal x,decimal top,decimal bottom)=>Path("member break",SectionInk.Support,(x,top),(x,(top+bottom)/2-3),(x-5,(top+bottom)/2-1),(x+5,(top+bottom)/2+1),(x,(top+bottom)/2+3),(x,bottom));
        void H(string text,decimal a,decimal b,decimal y,decimal? originA=null,decimal? originB=null)
        {
            L("dimension",SectionInk.Dimension,a,y,b,y);L("dimension tick",SectionInk.Dimension,a-2,y+2,a+2,y-2);L("dimension tick",SectionInk.Dimension,b-2,y+2,b+2,y-2);
            if(originA is {} oa)L("dimension extension",SectionInk.Dimension,a,oa,a,y-3);if(originB is {} ob)L("dimension extension",SectionInk.Dimension,b,ob,b,y-3);
            if(text.Length>0)T(text,(a+b)/2,y-11,8,SectionInk.Dimension,true);
        }
        void V(string text,decimal x,decimal a,decimal b,decimal from, bool left=false)
        {
            L("dimension",SectionInk.Dimension,x,a,x,b);L("dimension tick",SectionInk.Dimension,x-2,a-2,x+2,a+2);L("dimension tick",SectionInk.Dimension,x-2,b-2,x+2,b+2);
            L("dimension extension",SectionInk.Dimension,from,a,x+(left?-3:3),a);L("dimension extension",SectionInk.Dimension,from,b,x+(left?-3:3),b);
            if(text.Length>0)T(text,x+(left?-14:3),(a+b)/2-5);
        }
        void IBeam(decimal x,decimal top,decimal bottom,decimal half=10)
        {Path("I support",SectionInk.Support,(x-half,top),(x+half,top),(x+half,top+2),(x+1,top+2),(x+1,bottom-2),(x+half,bottom-2),(x+half,bottom),(x-half,bottom),(x-half,bottom-2),(x-1,bottom-2),(x-1,top+2),(x-half,top+2),(x-half,top));}
        void Wall(decimal x,decimal top,decimal bottom,bool pocket=false,decimal pocketTop=58,decimal pocketBottom=69)
        {
            var left=x-16;var right=x+16;
            Path("wall outline",SectionInk.Support,(left,top),(left,bottom),(right,bottom));
            if(pocket)Path("wall pocket",SectionInk.Support,(right,top),(right,pocketTop),(x-2,pocketTop),(x-2,pocketBottom),(right,pocketBottom),(right,bottom));
            else L("wall outline",SectionInk.Support,right,top,right,bottom);
            L("wall cap",SectionInk.Support,left-8,top,right+8,top);L("wall base",SectionInk.Support,left-8,bottom,right+8,bottom);
            for(var y=top+9;y<bottom+32;y+=11)
            {
                var ax=left;var ay=y;var bx=right;var by=y-32;if(ay>bottom){ax+=ay-bottom;ay=bottom;}if(by<top){bx-=top-by;by=top;}
                if(ax<bx)
                {
                    // Clip each hatch to the concrete, including the open pocket.
                    var cuts=new SortedSet<decimal>{0,1};var dx=bx-ax;var dy=by-ay;
                    if(pocket){foreach(var edge in new[]{x-2,right}){var t=(edge-ax)/dx;if(t>0&&t<1)cuts.Add(t);}foreach(var edge in new[]{pocketTop,pocketBottom}){var t=(edge-ay)/dy;if(t>0&&t<1)cuts.Add(t);}}
                    var cc=cuts.ToArray();for(var i=0;i<cc.Length-1;i++){var lo=cc[i];var hi=cc[i+1];var mid=(lo+hi)/2;var mx=ax+dx*mid;var my=ay+dy*mid;if(pocket&&mx>x-2&&my>pocketTop&&my<pocketBottom)continue;L("concrete hatch",SectionInk.Support,ax+dx*lo,ay+dy*lo,ax+dx*hi,ay+dy*hi);}
                }
            }
            Path("wall break",SectionInk.Support,(x-5,bottom),(x-2,bottom-4),(x+1,bottom+5),(x+4,bottom));
        }
        T("Section "+c.Code,182,6,12,SectionInk.Text);
        if(c.Special){labels.Clear();T(c.Girder?"SP Girder":"SP Joist",132,49,25,SectionInk.Text,true);T("Section",132,83,25,SectionInk.Text,true);return new(c.Code,[],labels.ToImmutable());}
        if(c.SidePlate)
        {
            const decimal cx=88;Center(cx,25,153);
            Path("column side flanges",SectionInk.Support,(cx-11,49),(cx-11,153),(cx-7,153),(cx-7,51),(cx+7,51),(cx+7,153),(cx+11,153),(cx+11,49),(cx-11,49));
            Path("column top chord",SectionInk.Member,(cx-13,47),(cx-1,47),(cx-1,59),(cx+1,59),(cx+1,47),(cx+13,47));
            Path("column bottom chord",SectionInk.Member,(cx-13,155),(cx-1,155),(cx-1,145),(cx+1,145),(cx+1,155),(cx+13,155));
            var memberTop=c.Code switch {"702a"=>34m,"702b" or "702c"=>46m,"703"=>34m,"703a"=>45m,_=>35m};
            var memberBottom=c.Code is "703" or "703a"?107m:106m;var plateBottom=c.Code switch {"702"=>74m,"702a"=>90m,"702b"=>73m,"702c"=>91m,"703"=>92m,_=>89m};
            var plateTop=c.Code is "702b" or "702c"?52m:54m;var plateRight=c.Code is "702a" or "702c"?116m:114m;
            var ink=c.Code.StartsWith("703",StringComparison.Ordinal)?SectionInk.Member:SectionInk.Support;
            Path("side member upper flange",ink,(cx+11,memberTop+4),(181,memberTop+4),(181,memberTop),(cx+15,memberTop),(cx+15,memberTop+4));
            Path("side member lower flange",ink,(cx+11,memberBottom-4),(181,memberBottom-4),(181,memberBottom),(cx+15,memberBottom),(cx+15,memberBottom-4));
            Path("side connection plate",SectionInk.Support,(cx+11,plateTop),(plateRight,plateTop),(plateRight,plateBottom),(cx+11,plateBottom),(cx+11,plateTop));
            Break(181,memberTop-11,memberBottom+10);H("",cx,cx+11,28,47,47);V("",c.Code is "702b"?136:144,plateTop,plateBottom,cx+11);V("",c.Code is "703" or "703a"?163:144,memberTop,plateTop,cx+15);
            if(c.Code is "703" or "703a")V("",163,memberTop,memberBottom,181);
            return new(c.Code,strokes.ToImmutable(),labels.ToImmutable());
        }
        if(c.BottomBearing)
        {
            var cx=c.ExtendedChord?121m:88m;var tip=c.ExtendedChord?31m:cx-7;const decimal end=222,top=59,bottom=112;
            L("top chord",SectionInk.Member,tip,top,end,top);L("bottom chord",SectionInk.Member,tip,bottom,end,bottom);L("end vertical",SectionInk.Member,tip,top,tip,bottom);
            if(c.ExtendedChord)Path("continuous open web",SectionInk.Support,(tip,bottom),((tip+cx)/2,top),(cx,bottom),((cx+end)/2,top),(end,bottom));
            else Path("open web",SectionInk.Support,(tip,top),((tip+end)/2,bottom),(end-10,top),(end,top+8));
            Break(end,top-13,bottom+15);
            if(c.Bearing==SupportKind.Beam){Center(cx,25,159);IBeam(cx,bottom,bottom+47);H("EXT.",tip,cx,43,top,top);H("SH",cx,cx+7,30,bottom,bottom);}
            else
            {
                Wall(cx-1,bottom+1,158);var wallFace=cx+15;
                if(c.ExtendedChord){H("EXT.",tip,cx-2,26,top,top);H("",cx-2,wallFace,26,bottom,bottom);T("Offset from",wallFace+2,30);T("face of wall",wallFace+2,41);}
                else {H("",tip,wallFace,36,top,bottom);T("Offset from",wallFace+3,26);T("face of wall",wallFace+3,37);}
            }
            V("BD",c.ExtendedChord?175:173,top,bottom,173,true);
            return new(c.Code,strokes.ToImmutable(),labels.ToImmutable());
        }
        var cxMain=c.Paired?132m:94m;
        var face=c.FaceReferenced||c.Code is "700b" or "704" or "704a" or "705" or "705a";
        var iColumn=c.Code is "612" or "613" or "708a" or "709a";
        var pocket=c.Code is "604a" or "604c" or "700a";
        var columnUnderBeam=c.BottomAtColumn && c.Code!="710";
        var tc=c.Girder?54m:77m;var seat=c.Girder?80m:87m;var bc=c.Girder?126m:127m;
        if(c.Code=="616"){tc=77;seat=87;}
        Center(cxMain,20,155);
        if(c.Bearing==SupportKind.ConcreteWall)
        {
            var wallCenter=pocket||c.Code=="700b"?cxMain-15:cxMain;var wallTop=c.TallSupport?15m:seat;
            Wall(wallCenter,wallTop,152,pocket,tc-2,seat+2);
            if(c.Code is "604a" or "700a")Path("pocket bearing angle",SectionInk.Support,(cxMain-17,seat+2),(cxMain-6,seat+2),(cxMain-6,seat+14),(cxMain-3,seat+14),(cxMain-3,seat+5));
        }
        else if(c.Bearing==SupportKind.Column)
        {
            if(c.Code is "605b" or "605c" or "710a")IBeam(cxMain,seat,153,c.Code=="710a"?11:14);
            else
            {
                var top=c.TallSupport?34m:c.Code is "609b" or "609c" or "707b"?seat:seat-2;
                var half=iColumn?13m:16m;
                L("column side",SectionInk.Support,cxMain-half,top,cxMain-half,152);L("column side",SectionInk.Support,cxMain+half,top,cxMain+half,152);
                L("column cap",SectionInk.Support,cxMain-half-7,top,cxMain+half+7,top);L("column base",SectionInk.Support,cxMain-half-7,152,cxMain+half+7,152);
                if(c.HasEdge && c.Code is not ("609b" or "609c" or "707b"))L("overhanging cap plate",SectionInk.Support,cxMain-half-2,seat,cxMain+half+11,seat);
                if(iColumn)
                {
                    Path("I column web",SectionInk.ColumnWeb,(cxMain-10,top),(cxMain-10,52),(cxMain-2,56),(cxMain-2,tc-3),(cxMain+2,tc-3),(cxMain+2,56),(cxMain+10,52),(cxMain+10,top));
                    Path("I column web",SectionInk.ColumnWeb,(cxMain-10,153),(cxMain-10,133),(cxMain-2,130),(cxMain-2,seat+17),(cxMain+2,seat+17),(cxMain+2,130),(cxMain+10,133),(cxMain+10,153));
                }
            }
        }
        else if(c.Bearing==SupportKind.JoistGirder)
        {
            Path("girder upper angles",SectionInk.Support,(cxMain-11,seat),(cxMain-2,seat),(cxMain-2,seat+12),(cxMain+2,seat+12),(cxMain+2,seat),(cxMain+11,seat));
            Path("girder lower angles",SectionInk.Support,(cxMain-11,146),(cxMain-2,146),(cxMain-2,135),(cxMain+2,135),(cxMain+2,146),(cxMain+11,146));
            if(c.Paired)Path("girder web",SectionInk.Girder,(cxMain-62,bc),(cxMain,144),(cxMain+62,bc));
            else Path("girder web",SectionInk.Girder,(cxMain,144),(cxMain+62,bc));
        }
        else
        {
            IBeam(cxMain,c.Code=="616"?74:seat,columnUnderBeam?116:132);
            if(columnUnderBeam){Path("column under beam",SectionInk.Support,(cxMain-16,154),(cxMain-16,117),(cxMain-1,117),(cxMain-1,115),(cxMain+1,115),(cxMain+1,117),(cxMain+16,117),(cxMain+16,154));L("column base",SectionInk.Support,cxMain-25,154,cxMain+25,154);}
        }
        void Side(int sign)
        {
            decimal X(decimal x)=>cxMain+sign*x;void SL(string role,SectionInk ink,decimal x,decimal y,decimal a,decimal b)=>L(role,ink,X(x),y,X(a),b);
            void SP(string role,SectionInk ink,params (decimal X,decimal Y)[] pts)=>Path(role,ink,pts.Select(p=>(X(p.X),p.Y)).ToArray());
            void SH(string text,decimal a,decimal b,decimal y,decimal? oa=null,decimal? ob=null)
            {
                H("",X(a),X(b),y,oa,ob);var midpoint=(a+b)/2;
                // Source short dimensions use outboard captions; centering each caption over
                // tiny opposed EXT/SH spans would draw two labels on top of one another.
                var labelAt=text switch
                {
                    "EXT." when c.Paired=>decimal.Max(24,midpoint),
                    "EXT." when decimal.Abs(b-a)<22=>decimal.Min(a,b)-9,
                    "SH" when c.Paired=>decimal.Max(19,midpoint),
                    "SH"=>midpoint+8,
                    "BCX" when decimal.Abs(b-a)<20=>decimal.Max(38,midpoint),
                    "EDGE"=>41,
                    _=>midpoint
                };
                T(text,X(labelAt),text=="EDGE"?y-8:y-11,8,SectionInk.Dimension,true);
            }
            var end=c.Paired?105m:108m;var reference=face?16m:c.HasEdge?0m:0m;var tip=face?20m:pocket?-17m:c.ExtendedChord?(c.Paired?-3m:-48m):-8m;
            if(c.Paired&&c.ExtendedChord)tip=-10;
            var seatEnd=face?33m:iColumn?12m:10m;var diagonalStart=face?34m:iColumn?12m:10m;var lower=face?55m:c.HasEdge?48m:59m;var bottomStart=face?34m:c.HasEdge?22m:lower;
            if(c.Code=="604c"){tip=3;diagonalStart=19;}
            if(c.Code=="616"){tip=0;diagonalStart=17;lower=65;bottomStart=65;}
            SP("top chord",SectionInk.Member,(tip,tc),(end,tc));SP("seat chord",SectionInk.Member,(tip,tc),(tip,seat-2),(seatEnd,seat-2),(seatEnd,seat));
            SP("end diagonal",SectionInk.Member,(diagonalStart,seat),(lower+8,bc-4),(lower,bc-4),(lower,bc),(end,bc));
            if(bottomStart<lower)SP("bottom extension",SectionInk.Member,(lower,bc),(bottomStart,bc),(bottomStart,bc-6),(lower+2,bc-6));
            if(face)SP("face seat angle",SectionInk.Support,(16,seat),(34,seat),(34,seat+3),(19,seat+3),(19,seat+17),(16,seat+17),(16,seat));
            if(iColumn)SP("web seat",SectionInk.Support,(-12,seat+1),(15,seat+1),(15,seat+17),(-12,seat+17));
            if(c.Code=="616")SP("lower flange seat",SectionInk.Support,(1,seat),(17,seat),(17,seat+21),(1,seat+21));
            if(face||iColumn||c.HasEdge||columnUnderBeam||c.Code is "700" or "700a" or "710" or "710a")
            {
                var supportFace=face||c.HasEdge||columnUnderBeam?16m:1m;
                SP("bottom stabilizer",SectionInk.Support,(supportFace+4,bc+1),(supportFace+21,bc+1),(supportFace+21,bc+10),(supportFace+4,bc+10),(supportFace+4,bc+1));
                SL("stabilizer hole",SectionInk.Support,supportFace+12,bc+6,supportFace+13,bc+6);
            }
            Break(X(end),tc-13,bc+14);
            var extY=c.HasShoeHole?tc-22:tc-27;var extRef=face?16m:pocket?0m:reference;
            SH("EXT.",tip,extRef,extY,tc,tc);
            if(c.HasShoeHole){var hole=face?24m:c.HasEdge&&c.Code is not ("609b" or "609c" or "707b")?23m:7m;SL("shoe hole",SectionInk.Support,hole,tc-3,hole,seat+3);SH("SH",extRef,hole,tc-35,seat,seat);}
            var bd=face?65m:37m;V("BD",X(bd),tc,seat,X(seatEnd),sign<0);
            var clearanceFrom=face?16m:c.HasEdge?0m:0m;var clearEnd=face?58m:49m;
            var clearanceY=seat+(c.HasEdge?25:19);SH("Min Clear",clearanceFrom,clearEnd,clearanceY,seat,clearanceY);
            var bcxFrom=face||c.HasEdge||columnUnderBeam?16m:pocket?0m:0m;
            SH("BCX",bcxFrom,bottomStart,151,bc,bc);
            if(c.HasEdge)SH("EDGE",16,27,seat+9,seat,seat+9);
        }
        Side(1);if(c.Paired)Side(-1);
        return new(c.Code,strokes.ToImmutable(),labels.ToImmutable());
    }
    public static string Svg(string code)
    {
        var picture=For(code);var b=new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"528\" height=\"332\" viewBox=\"0 0 264 166\">");
        b.Append("<rect width=\"264\" height=\"166\" fill=\"").Append(Background).Append("\"/>");
        foreach(var s in picture.Strokes){b.Append("<polyline fill=\"none\" stroke=\"").Append(Color(s.Ink)).Append("\" stroke-width=\"").Append(s.Ink==SectionInk.Dimension?"0.65":"0.8").Append("\" points=\"");foreach(var p in s.Points)b.Append(F(p.X)).Append(',').Append(F(p.Y)).Append(' ');b.Append('"');if(s.Dashed)b.Append(" stroke-dasharray=\"7 3 1 3\"");b.Append("/>");}
        foreach(var t in picture.Captions)b.Append("<text font-family=\"Arial,sans-serif\" x=\"").Append(F(t.X)).Append("\" y=\"").Append(F(t.Y+t.Size*.82m)).Append("\" font-size=\"").Append(F(t.Size)).Append("\" fill=\"").Append(Color(t.Ink)).Append('"').Append(t.Centered?" text-anchor=\"middle\"":"").Append('>').Append(SecurityElement.Escape(t.Text)).Append("</text>");
        return b.Append("</svg>").ToString();
    }
    private static string F(decimal value)=>value.ToString("0.######",CultureInfo.InvariantCulture);
}
