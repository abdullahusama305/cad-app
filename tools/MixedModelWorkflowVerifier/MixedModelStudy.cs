using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

/// <summary>Synthetic performance workload, deliberately not a reconstructed customer design.</summary>
internal static class MixedModelStudy
{
    internal static PlanPoint Point(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Create(int joistsPerBay=50,int bays=10)
    {
        if(joistsPerBay<2||bays<1)throw new ArgumentException("Use at least two joists in each positive bay count.");
        const string plan="Mixed roof";var width=joistsPerBay*24m;var total=width*bays;
        var xs=Enumerable.Range(0,bays+1).Select(i=>new GridAxis(Guid.NewGuid(),(i+1).ToString(),GridAxisFamily.X,new(i*width),new(-60),new(420),GridBubblePlacement.Both,GridAxisDisplayState.Visible)).ToImmutableArray();
        var ys=new[]{0m,360m}.Select((y,i)=>new GridAxis(Guid.NewGuid(),i==0?"A":"B",GridAxisFamily.Y,new(y),new(-60),new(total+60),GridBubblePlacement.Both,GridAxisDisplayState.Visible)).ToImmutableArray();
        var system=new ReferenceSystem(Guid.NewGuid(),"Roof grid",new(0),new(0),xs.AddRange(ys));
        var supports=ImmutableArray.CreateBuilder<SupportElement>();var joists=ImmutableArray.CreateBuilder<JoistInstance>();var annotations=ImmutableArray.CreateBuilder<DrawingAnnotation>();
        var columns=new SupportElement[2,bays+1];
        for(var row=0;row<2;row++)for(var i=0;i<=bays;i++)
        {
            var pt=Point(i*width,row*360);var c=new SupportElement(Guid.NewGuid(),plan,"C"+(row*(bays+1)+i+1),SupportKind.Column,pt,pt,"01",null,null,0){Intersection=new(xs[i].Id,ys[row].Id)};
            columns[row,i]=c;supports.Add(c);
        }
        var definition=new JoistDefinition("18K4",new(360),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[]){DesignationEvidence=ApprovedDesignations.Verify("18K4","K")};
        for(var bay=0;bay<bays;bay++)
        {
            var pair=new SupportElement[2];
            for(var row=0;row<2;row++)
            {
                var isGirder=row==1&&bay%2==0;
                var s=new SupportElement(Guid.NewGuid(),plan,(isGirder?"G":"B")+(bay*2+row+1),isGirder?SupportKind.JoistGirder:SupportKind.Beam,columns[row,bay].Start,columns[row,bay+1].Start,"01",isGirder?"36G4N8K":null,null,0){StartColumn=new(columns[row,bay].Id,default),EndColumn=new(columns[row,bay+1].Id,default)};
                if(isGirder)s=s with {DesignationEvidence=ApprovedDesignations.Retain("36G4N8K","GIRDER","Synthetic workflow fixture; entered designation is not a structural selection."),GirderDetail=new(new(36),new(new(0)),new(new(0)),[],[])};
                pair[row]=s;supports.Add(s);
            }
            var bayIds=ImmutableArray.CreateBuilder<Guid>();
            for(var i=0;i<joistsPerBay;i++)
            {
                var id=Guid.NewGuid();bayIds.Add(id);
                joists.Add(new(id,plan,"01","P"+(joists.Count+1),definition){IsTemporaryMark=true,Placement=new(new(pair[0].Id,0){DistanceFromStart=new(12+i*24)},new(pair[1].Id,0){DistanceFromStart=new(12+i*24)}),Label=MemberLabel.Defaults});
            }
            foreach(var station in new[]{120m,240m})annotations.Add(new(Guid.NewGuid(),plan,AnnotationKind.HorizontalBridging,default,default,$"BR{bay+1}-{station}","Entered bridging material",1,null,bayIds.ToImmutable()){BridgingStations=Enumerable.Repeat(new Length(station),joistsPerBay).ToImmutableArray(),Division="01",BridgingPlane=BridgingPlane.Both});
            annotations.Add(new(Guid.NewGuid(),plan,AnnotationKind.PointDimension,Point(bay*width,-24),default,"","",1,null,[pair[0].Id]){DetailAnchors=[new(pair[0].Id,LabelAnchor.Start,default),new(pair[0].Id,LabelAnchor.End,default)],DimensionDirection=DimensionDirection.Aligned});
            annotations.Add(DeckZones.Create(plan,"Deck "+(bay+1),new([Point(bay*width,0),Point((bay+1)*width,0),Point((bay+1)*width,360),Point(bay*width,360)],90,new(36),new(){Supplier="Entered sample supplier",Product="Entered sample deck",Division="01",EndLap=new(2)}){MaximumSheetLength=new(360)}));
        }
        var p=new ProjectSnapshot(ProjectSnapshot.CurrentSchemaVersion,"Mixed-model workflow benchmark — synthetic",joists.ToImmutable()){
            Supports=supports.ToImmutable(),Annotations=annotations.ToImmutable(),ReferenceSystems=[system],Plans=[new(Guid.NewGuid(),plan,"Mixed framing and deck","S1",""){ReferenceSystemId=system.Id}],
            GridDimensions=Enumerable.Range(0,bays).Select(i=>new GridDimension(Guid.NewGuid(),system.Id,xs[i].Id,xs[i+1].Id,new(-48),new(0))).ToImmutableArray(),AutomaticMarking=new(),Catalog=BuiltInReferenceCatalog.Sji2020ExtendedAsd};
        p=DeckZoneWorkflows.Regenerate(p,p,p.Annotations.Where(a=>a.DeckZone is not null).Select(a=>a.Id));
        p=AutomaticMarking.Update(p,p);p.Validate();return p;
    }
}
