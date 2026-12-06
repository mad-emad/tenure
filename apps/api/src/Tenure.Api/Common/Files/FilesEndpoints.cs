using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Common.Files;

/// <summary>The download route of <c>Common/Files</c> (05-architecture.md API-56, prefix <c>files</c>).</summary>
public sealed class FilesEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var files = app.MapApiGroup("files", tag: "files");
        DownloadFile.Map(files);
    }
}
