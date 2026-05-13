using System.Net;
using System.Net.Http.Json;
using System.Text;
using OrderTracking.Contracts.Requests;
using OrderTracking.Contracts.Responses;
using Xunit;

namespace OrderTracking.Presentation.Api.Tests;

public sealed class TaskApiHttpTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TaskApiHttpTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        factory.SpyPublisher.Clear();
    }

    [Fact]
    public async Task PostTasks_WithEmptyTitle_Returns400()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("   ", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTasks_WithLongTitle_Returns400()
    {
        var client = _factory.CreateClient();
        var title = new string('x', 201);

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest(title, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTasks_WithInvalidPriority_Returns400()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("Valid title", "UltraHigh"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTasks_WithMalformedJson_Returns400()
    {
        var client = _factory.CreateClient();
        using var content = new StringContent("{title:\"bad\"}", Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/tasks", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTasks_DefaultPriority_IsMedium()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("Hello", null));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(task);
        Assert.Equal("Medium", task!.Priority);
        Assert.False(task.IsCompleted);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public async Task GetTasks_ReturnsAllTasks()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("A", null));
        await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("B", "Low"));

        var response = await client.GetAsync("/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<TaskResponse[]>();
        Assert.NotNull(list);
        Assert.Equal(2, list!.Length);
        Assert.Contains(list, t => t.Title == "A");
        Assert.Contains(list, t => t.Title == "B");
    }

    [Fact]
    public async Task PutComplete_SecondCall_Returns409()
    {
        var client = _factory.CreateClient();
        var create = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("x", null));
        var created = await create.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(created);

        var first = await client.PutAsync($"/tasks/{created!.Id}/complete", null);
        var second = await client.PutAsync($"/tasks/{created.Id}/complete", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task PutComplete_UnknownId_Returns404()
    {
        var client = _factory.CreateClient();
        var id = Guid.NewGuid();

        var response = await client.PutAsync($"/tasks/{id}/complete", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTask_RemovesTask()
    {
        var client = _factory.CreateClient();
        var create = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("gone", null));
        var created = await create.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(created);

        var delete = await client.DeleteAsync($"/tasks/{created!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var list = await client.GetFromJsonAsync<TaskResponse[]>("/tasks");
        Assert.DoesNotContain(list!, t => t.Id == created.Id);
    }

    [Fact]
    public async Task DeleteTask_UnknownId_Returns404()
    {
        var client = _factory.CreateClient();

        var response = await client.DeleteAsync($"/tasks/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
