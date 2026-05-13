using System.Net;
using System.Net.Http.Json;
using OrderTracking.Contracts.Requests;
using OrderTracking.Contracts.Responses;
using Xunit;

namespace OrderTracking.Presentation.Api.Tests;

public sealed class TaskCompletionTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TaskCompletionTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        factory.SpyPublisher.Clear();
    }

    [Fact]
    public async Task CompleteTask_WhenTaskExists_ShouldPublishTaskCompletedEvent()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/tasks",
            new CreateTaskRequest("Buy milk", "High"));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdTask = await createResponse.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(createdTask);
        Assert.Equal("Buy milk", createdTask!.Title);
        Assert.False(createdTask.IsCompleted);
        Assert.Null(createdTask.CompletedAt);
        Assert.Equal("High", createdTask.Priority);

        var completeResponse = await client.PutAsync($"/tasks/{createdTask.Id}/complete", content: null);

        Assert.Equal(HttpStatusCode.NoContent, completeResponse.StatusCode);

        var publishedEvent = Assert.Single(_factory.SpyPublisher.PublishedEvents);
        Assert.Equal(createdTask.Id, publishedEvent.TaskId);
        Assert.Equal("Buy milk", publishedEvent.Title);
        Assert.Equal("High", publishedEvent.Priority);
        Assert.NotEqual(default, publishedEvent.CompletedAt);
    }
}
