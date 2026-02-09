namespace Ignixa.Anonymizer.CommandLineTool;

public class AnonymizationToolOptions
{
    public bool IsRecursive { get; set; }
    public bool SkipExistedFile { get; set; }
    public bool ValidateInput { get; set; }
    public bool ValidateOutput { get; set; }
}
