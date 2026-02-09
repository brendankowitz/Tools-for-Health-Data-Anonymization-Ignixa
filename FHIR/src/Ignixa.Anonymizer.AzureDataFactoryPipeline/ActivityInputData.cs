namespace Ignixa.Anonymizer.AzureDataFactoryPipeline;

public class ActivityInputData
{
    public string SourceStorageConnectionString { get; set; } = null!;
    public string DestinationStorageConnectionString { get; set; } = null!;
    public string SourceContainerName { get; set; } = null!;
    public string DestinationContainerName { get; set; } = null!;
    public string SourceFolderPath { get; set; } = null!;
    public string DestinationFolderPath { get; set; } = null!;
    public bool SkipExistedFile { get; set; }
}
