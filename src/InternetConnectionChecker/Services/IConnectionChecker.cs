// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IConnectionChecker.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A service to check whether the internet connection is available or not.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace InternetConnectionChecker.Services;

/// <inheritdoc cref="IDisposable"/>
/// <summary>
/// A service to check whether the internet connection is available or not.
/// </summary>
/// <seealso cref="IDisposable"/>
public interface IConnectionChecker : IDisposable
{
    /// <summary>
    /// Gets the host that is pinged.
    /// </summary>
    string Host { get; }

    /// <summary>
    /// Gets the time to wait for a ping reply.
    /// </summary>
    TimeSpan Timeout { get; }

    /// <summary>
    /// Checks whether the internet connection is available or not.
    /// </summary>
    /// <returns>A <see cref="bool"/> value indicating whether the internet connection is available or not.</returns>
    bool IsConnected();
}
