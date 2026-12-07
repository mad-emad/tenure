using System.Net;
using System.Net.Http.Headers;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Integration")]
public sealed class ExpenseReceiptsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Simultaneous_uploads_cannot_exceed_the_item_receipt_limit()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var owner = await org.AddPersonAsync(Ct);
        var category = await org.AddCategoryAsync(Ct);
        using var claimant = await AuthedClient.ForAsync(owner, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var request = await ExpenseTestData.FileAsync(claimant, category.Id, org.Today, Ct);
        var item = Assert.Single(request.Items);
        var path = $"/api/v1/expense-requests/{request.Id}/items/{item.Id}/receipts";

        using var forbidden = await UploadAsync(admin, path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        for (var i = 0; i < 4; i++)
        {
            using var uploaded = await UploadAsync(claimant, path);
            Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        }

        var responses = await Task.WhenAll(
            UploadAsync(claimant, path),
            UploadAsync(claimant, path)
        );
        using var first = responses[0];
        using var second = responses[1];
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        await Problems.AssertAsync(
            Assert.Single(responses, response => response.StatusCode != HttpStatusCode.Created),
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string path)
    {
        using var file = new ByteArrayContent("%PDF-1.7\nSAMPLE"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        using var form = new MultipartFormDataContent { { file, "file", "sample-receipt.pdf" } };
        return await client.PostAsync(path, form, Ct);
    }
}
