using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class GridDimensionDialog : OperationDialog
{
    public GridDimensionDialog(ProjectWorkspace workspace, GridDimension dimension, Action changed)
        : base("Edit Labels — dimension", 470, 610)
    {
        var system = workspace.ReferenceSystems.Single(s => s.Id == dimension.ReferenceSystemId);
        Message("Measured distance: " + GridDimensionOperations.Measure(system, dimension).ToArchitecturalExact());
        var text = TextField("Custom dimension text (blank shows the measurement)", dimension.TextOverride ?? "");
        var line = TextField("Dimension line coordinate", dimension.LineCoordinate.ToArchitecturalExact());
        var offset = TextField("Label offset along the dimension", dimension.LabelOffset.ToArchitecturalExact());
        var normal=TextField("Label offset away from the dimension line",dimension.LabelNormalOffset.ToArchitecturalExact());
        var rotation=TextField("Label Rotation (degrees from dimension line; blank = automatic)",dimension.LabelRotationDegrees?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"");
        var height=TextField("Label Height (model inches; blank = default)",dimension.LabelHeight?.ToArchitecturalExact()??"");
        var defaultPosition=new System.Windows.Controls.CheckBox {Content="Default Position — reset both label offsets",Margin=new Thickness(0,7,0,5)};Fields.Children.Add(defaultPosition);
        Message("Custom text changes only the label. Geometry and measured distance remain linked to the axes.");
        Accept.Click += (_, _) => Commit(() =>
        {
            workspace.ReplaceGridDimension(dimension with { TextOverride = DimensionText.Normalize(text.Text),
                LineCoordinate = Length.Parse(line.Text), LabelOffset = defaultPosition.IsChecked==true?Length.Zero:Length.Parse(offset.Text),LabelNormalOffset=defaultPosition.IsChecked==true?Length.Zero:Length.Parse(normal.Text),
                LabelHeight=string.IsNullOrWhiteSpace(height.Text)?null:Length.Parse(height.Text),LabelRotationDegrees=string.IsNullOrWhiteSpace(rotation.Text)?null:decimal.Parse(rotation.Text,System.Globalization.CultureInfo.InvariantCulture) });
            changed();
        });
    }
}
