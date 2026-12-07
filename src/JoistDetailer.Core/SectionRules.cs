using System.Globalization;
namespace JoistDetailer.Core;

public enum SectionRounding { Exact, Nearest, Up, Down }
public sealed record SectionValueRule(string? Formula=null,SectionRounding Rounding=SectionRounding.Exact,Length? Increment=null)
{
    public void Validate()
    {
        if(!Enum.IsDefined(Rounding) || Rounding==SectionRounding.Exact && Increment is not null || Rounding!=SectionRounding.Exact && Increment is not {Inches:>0})
            throw new ArgumentException("Choose Exact without an increment, or a rounding direction with a positive increment.");
        if(Formula is not null)SectionFormula.Validate(Formula);
    }
    public Length? Round(Length? value)
    {
        Validate();if(value is null || Rounding==SectionRounding.Exact)return value;
        var step=Increment!.Value.Inches;var n=value.Value.Inches;var remainder=n%step;
        var truncated=new Length(n)-new Length(remainder);
        if(remainder==0)return truncated;
        var magnitude=decimal.Abs(remainder);
        var adjust=Rounding switch {SectionRounding.Nearest=>magnitude>=(new Length(step)-new Length(magnitude)).Inches?Math.Sign(n):0,SectionRounding.Up=>n>0?1:0,_=>n<0?-1:0};
        return truncated+new Length(step)*adjust;
    }
    public override string ToString()=> (Formula??"Entered")+"; "+Rounding+(Increment is {} i?" "+i.ToArchitecturalExact():"");
}
public sealed record SectionRules(SectionValueRule? EXT=null,SectionValueRule? Clear=null,SectionValueRule? SH=null,SectionValueRule? BCX=null)
{
    public void Validate(bool hasHole){foreach(var r in new[]{EXT,Clear,SH,BCX})r?.Validate();if(!hasHole && SH is not null)throw new ArgumentException("This picture has no SH field; clear its SH rule.");}
    public EndDetail Evaluate(EndDetail input,Length? face)
    {
        var vars=new Dictionary<string,decimal?>(StringComparer.OrdinalIgnoreCase) {
            ["EXT"]=input.TopExtension.Inches,["C"]=input.Clearance?.Inches,["SH"]=input.SeatHole?.Inches,["BCX"]=input.BottomChordExtension?.Inches,
            ["BD"]=input.BearingDepth?.Inches,["FACE"]=face?.Inches,["EDGE"]=input.SectionParameters?.Edge?.Inches,["OFFSET"]=input.SectionParameters?.Offset?.Inches,
            ["TH"]=input.SectionParameters?.TH?.Inches,["TH2"]=input.SectionParameters?.TH2?.Inches};
        Length? Value(SectionValueRule? r,Length? old)=>r?.Formula is {} f?new(SectionFormula.Evaluate(f,vars)):old;
        return input with {TopExtension=Value(EXT,input.TopExtension)!.Value,Clearance=Value(Clear,input.Clearance),SeatHole=Value(SH,input.SeatHole),BottomChordExtension=Value(BCX,input.BottomChordExtension)};
    }
    public EndDetail Round(EndDetail d)=>d with {TopExtension=EXT?.Round(d.TopExtension)??d.TopExtension,Clearance=Clear is null?d.Clearance:Clear.Round(d.Clearance),SeatHole=SH is null?d.SeatHole:SH.Round(d.SeatHole),BottomChordExtension=BCX is null?d.BottomChordExtension:BCX.Round(d.BottomChordExtension)};
}

/// <summary>Bounded arithmetic over raw inches. No scripting, member access, files, functions or implicit units.</summary>
public static class SectionFormula
{
    private static readonly HashSet<string> Names=new(["EXT","C","SH","BCX","BD","FACE","EDGE","OFFSET","TH","TH2"],StringComparer.OrdinalIgnoreCase);
    public static void Validate(string text)=>_ = new Parser(text,null).Read();
    public static decimal Evaluate(string text,IReadOnlyDictionary<string,decimal?> inputs)=>new Parser(text,inputs).Read();
    private sealed class Parser
    {
        private readonly string text;private readonly IReadOnlyDictionary<string,decimal?>? inputs;private int at,depth;
        public Parser(string text,IReadOnlyDictionary<string,decimal?>? inputs){ArgumentException.ThrowIfNullOrWhiteSpace(text);if(text.Length>256)throw new ArgumentException("Limit a section formula to 256 characters.");this.text=text;this.inputs=inputs;}
        private char Peek {get{while(at<text.Length && char.IsWhiteSpace(text[at]))at++;return at<text.Length?text[at]:'\0';}}
        private bool Take(char c){if(Peek!=c)return false;at++;return true;}
        public decimal Read(){try{var n=Sum();if(Peek!='\0')throw new ArgumentException("Unexpected formula text at character "+(at+1)+". Use decimal inches and + - * / ( ).");return n;}catch(OverflowException){throw new ArgumentException("Section formula exceeds exact decimal precision.");}}
        private decimal Sum(){var n=Product();while(true){if(Take('+'))n=inputs is null?Skip(Product()): (new Length(n)+new Length(Product())).Inches;else if(Take('-'))n=inputs is null?Skip(Product()):(new Length(n)-new Length(Product())).Inches;else return n;}}
        private static decimal Skip(decimal value)=>1;
        private decimal Product(){var n=Atom();while(true){if(Take('*')){var r=Atom();n=inputs is null?1:(new Length(n)*r).Inches;}else if(Take('/')){var r=Atom();if(inputs is null){n=1;continue;}if(r==0)throw new ArgumentException("Section formula divides by zero.");var q=n/r;if((new Length(q)*r).Inches!=n)throw new ArgumentException("Section formula division is not exact in decimal inches. Enter an explicit decimal value.");n=q;}else return n;}}
        private decimal Atom()
        {
            if(++depth>32)throw new ArgumentException("Section formula is nested too deeply.");
            try
            {
                if(Take('+'))return Atom();if(Take('-'))return -Atom();
                if(Take('(')){var n=Sum();if(!Take(')'))throw new ArgumentException("Section formula needs a closing parenthesis.");return n;}
                var c=Peek;var start=at;
                if(char.IsAsciiLetter(c)){while(at<text.Length && char.IsAsciiLetterOrDigit(text[at]))at++;var name=text[start..at].ToUpperInvariant();if(!Names.Contains(name))throw new ArgumentException("Unknown section variable: "+name);if(inputs is null)return 1;if(!inputs.TryGetValue(name,out var n) || n is null)throw new ArgumentException("Section formula needs an entered "+name+" value.");return n.Value;}
                while(at<text.Length && (char.IsAsciiDigit(text[at]) || text[at]=='.'))at++;
                if(start==at)throw new ArgumentException("Use decimal inches or an available section variable.");
                var token=text[start..at];if(token.StartsWith('.'))token="0"+token;if(token.EndsWith('.'))token+="0";
                try{return Length.Parse(token+"\"").Inches;}catch(FormatException ex){throw new ArgumentException("Use an exactly representable decimal value in the section formula.",ex);}
            }
            finally{depth--;}
        }
    }
}
