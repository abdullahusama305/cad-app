using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed class DeckScheduleDraft
{
    public ObservableCollection<DeckPageDraft> Pages {get;}=[];
    public int Screws10 {get;set;}
    public int Screws12 {get;set;}
    public int Washers {get;set;}
    public int SumpPans {get;set;}
    public bool LastShopOrder {get;set;}
    public static DeckScheduleDraft From(DeckSchedule? schedule)
    {
        var draft=new DeckScheduleDraft();if(schedule is null)return draft;
        foreach(var page in schedule.Pages)draft.Pages.Add(DeckPageDraft.From(page));draft.Screws10=schedule.Fasteners.Screws10;draft.Screws12=schedule.Fasteners.Screws12;draft.Washers=schedule.Fasteners.Washers;draft.SumpPans=schedule.Fasteners.SumpPans;draft.LastShopOrder=schedule.LastShopOrder;return draft;
    }
    public DeckSchedule? ToSchedule()
    {
        if(Pages.Count==0)return null;
        var schedule=new DeckSchedule(Pages.Select(p=>p.ToPage()).ToImmutableArray()){Fasteners=new(Screws10,Screws12,Washers,SumpPans),LastShopOrder=LastShopOrder};DeckSchedules.Validate(schedule);return schedule;
    }
}
public sealed class DeckPageDraft
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public string Supplier {get;set;}="";
    public string Product {get;set;}="";
    public string Division {get;set;}="01";
    public string Width {get;set;}="36\"";
    public string WeightPsf {get;set;}="";
    public DeckVentilation Ventilation {get;set;}
    public bool DomesticMaterial {get;set;}
    public bool UnderwritersLaboratories {get;set;}
    public bool FactoryMutual {get;set;}
    public bool IsExtra {get;set;}
    public string Revision {get;set;}="";
    public DateTime? RevisionDate {get;set;}
    public string Prefix {get;set;}="";
    public string Note1 {get;set;}="";public string Note2 {get;set;}="";public string Note3 {get;set;}="";public string Note4 {get;set;}="";public string Note5 {get;set;}="";
    public ObservableCollection<DeckBundleDraft> Bundles {get;}=[];
    public ObservableCollection<DeckAccessoryDraft> Accessories {get;}=[];
    public string Label=>(IsExtra?"EXTRA — ":"")+(Supplier.Length==0?"New supplier":Supplier)+" / "+(Product.Length==0?"New product":Product)+" / "+Division;
    public static DeckPageDraft From(DeckSchedulePage p)
    {
        var d=new DeckPageDraft {Id=p.Id,Supplier=p.Supplier,Product=p.Product,Division=p.Division,Width=p.Width.ToArchitecturalExact(),WeightPsf=p.WeightPsf?.ToString(CultureInfo.InvariantCulture)??"",Ventilation=p.Ventilation,DomesticMaterial=p.DomesticMaterial,UnderwritersLaboratories=p.UnderwritersLaboratories,FactoryMutual=p.FactoryMutual,IsExtra=p.IsExtra,Revision=p.Revision,RevisionDate=p.RevisionDate?.ToDateTime(TimeOnly.MinValue),Prefix=p.Prefix,
            Note1=p.Notes.ElementAtOrDefault(0)??"",Note2=p.Notes.ElementAtOrDefault(1)??"",Note3=p.Notes.ElementAtOrDefault(2)??"",Note4=p.Notes.ElementAtOrDefault(3)??"",Note5=p.Notes.ElementAtOrDefault(4)??""};
        foreach(var b in p.Bundles)d.Bundles.Add(new(){Id=b.Id,SourceZoneId=b.SourceZoneId,BundleNumber=b.BundleNumber,Mark=b.Mark,Quantity=b.Quantity,Length=b.Length.ToArchitecturalExact()});foreach(var a in p.Accessories)d.Accessories.Add(DeckAccessoryDraft.From(a));return d;
    }
    public DeckSchedulePage ToPage()=>new(Id,Supplier.Trim(),Product.Trim(),Division.Trim(),Core.Length.Parse(Width),Bundles.Select(b=>b.ToBundle()).ToImmutableArray(),Accessories.Select(a=>a.ToAccessory()).ToImmutableArray())
    {WeightPsf=string.IsNullOrWhiteSpace(WeightPsf)?null:decimal.Parse(WeightPsf,CultureInfo.InvariantCulture),Ventilation=Ventilation,DomesticMaterial=DomesticMaterial,UnderwritersLaboratories=UnderwritersLaboratories,FactoryMutual=FactoryMutual,IsExtra=IsExtra,Revision=Revision.Trim(),RevisionDate=RevisionDate is {} date?DateOnly.FromDateTime(date):null,Prefix=Prefix.Trim(),Notes=new[]{Note1,Note2,Note3,Note4,Note5}.Select(n=>n.Trim()).Reverse().SkipWhile(n=>n.Length==0).Reverse().ToImmutableArray()};
}
public sealed class DeckBundleDraft
{
    public Guid? SourceZoneId {get;set;}
    public Guid Id {get;set;}=Guid.NewGuid();public string BundleNumber {get;set;}="";public string Mark {get;set;}="";public int Quantity {get;set;}=1;public string Length {get;set;}="";
    public DeckBundle ToBundle()=>new(Id,BundleNumber.Trim(),Mark.Trim(),Quantity,Core.Length.Parse(Length)){SourceZoneId=SourceZoneId};
}
public sealed class DeckAccessoryDraft
{
    public Guid Id {get;set;}=Guid.NewGuid();public string Mark {get;set;}="";public string Type {get;set;}="";public int Quantity {get;set;}=1;public string Length {get;set;}="";public string A {get;set;}="";public string B {get;set;}="";public string C {get;set;}="";public string Angle {get;set;}="";public string Gauge {get;set;}="";public string RequisitionNumber {get;set;}="";
    public static DeckAccessoryDraft From(DeckAccessory a)=>new(){Id=a.Id,Mark=a.Mark,Type=a.Type,Quantity=a.Quantity,Length=a.Length?.ToArchitecturalExact()??"",A=a.A?.ToArchitecturalExact()??"",B=a.B?.ToArchitecturalExact()??"",C=a.C?.ToArchitecturalExact()??"",Angle=a.AngleDegrees?.ToString(CultureInfo.InvariantCulture)??"",Gauge=a.Gauge,RequisitionNumber=a.RequisitionNumber};
    public DeckAccessory ToAccessory()
    {
        Core.Length? L(string x)=>string.IsNullOrWhiteSpace(x)?null:Core.Length.Parse(x);
        return new(Id,Mark.Trim(),Type.Trim(),Quantity){Length=L(Length),A=L(A),B=L(B),C=L(C),AngleDegrees=string.IsNullOrWhiteSpace(Angle)?null:decimal.Parse(Angle,CultureInfo.InvariantCulture),Gauge=Gauge.Trim(),RequisitionNumber=RequisitionNumber.Trim()};
    }
}
