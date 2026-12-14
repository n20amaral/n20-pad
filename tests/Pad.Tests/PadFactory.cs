using Microsoft.AspNetCore.Mvc.Testing;

namespace Pad.Tests;

/// <summary>The app in memory, as Kubernetes and the browser would reach it.</summary>
public class PadFactory : WebApplicationFactory<Program>;
