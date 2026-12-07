namespace JoistDetailer.Core;
public static class GridDimensionLabels
{
    public static DraftLabel Label(ReferenceSystem system,GridDimension dimension,int drawingScale)
    {
        var g=GridGeometry.Dimension(system,dimension);var height=dimension.LabelHeight??new Length(drawingScale*.1m);
        var angle=Rotation(system,dimension with {LabelRotationDegrees=null});var (x,y)=PlanTransform.Trig(angle);var gap=height.Inches*.5m+drawingScale*.04m;
        return new(GridGeometry.Round(new(new(g.Label.X.Inches-y*gap),new(g.Label.Y.Inches+x*gap))),DimensionPreferences.GridText(system,dimension),Rotation(system,dimension))
            {TextHeight=height,Style=new(){Height=height,Justification=TextJustification.MiddleCenter,Layer="DIMENSIONS"}};
    }
    /// <summary>World-space readable line angle plus the entered relative label rotation.</summary>
    public static decimal Rotation(ReferenceSystem system,GridDimension dimension)
    {
        _=GridGeometry.Dimension(system,dimension);
        var axis=system.Axes.Single(a=>a.Id==dimension.FirstAxisId);
        var angle=PlanTransform.Normalize(axis.Transform.Degrees+(axis.Family==GridAxisFamily.Y?90:0))%180;
        if(angle>90)angle-=180;
        return angle+(dimension.LabelRotationDegrees??0);
    }
}
