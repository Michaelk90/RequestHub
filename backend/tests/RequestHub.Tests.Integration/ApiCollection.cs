using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Shares a single <see cref="ApiFactory"/> (one SQL Server container) across every test
/// class in the assembly. Test classes join with <c>[Collection("Api")]</c>.
///
/// This replaces per-class <c>IClassFixture&lt;ApiFactory&gt;</c>: with one container per
/// class, several classes spin up SQL Server containers concurrently and contend for
/// resources, which surfaced as sporadic 500s. One shared container also runs faster.
/// xUnit runs a collection's tests sequentially, so tests don't race on the shared DB.
/// </summary>
[CollectionDefinition("Api")]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>;
