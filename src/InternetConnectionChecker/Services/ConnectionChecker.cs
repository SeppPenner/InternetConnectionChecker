// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConnectionChecker.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A service to check whether the internet connection is available or not.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace InternetConnectionChecker.Services;

/// <inheritdoc cref="IConnectionChecker"/>
/// <summary>
/// A service to check whether the internet connection is available or not.
/// </summary>
/// <seealso cref="IConnectionChecker"/>
public sealed class ConnectionChecker : IConnectionChecker
{
    /// <summary>
    /// The host that is pinged when no other host is given, the public Google DNS server.
    /// </summary>
    public const string DefaultHost = "8.8.8.8";

    /// <summary>
    /// The time to wait for a ping reply when no other timeout is given. Long enough that a slow but
    /// working connection is not reported as down, short enough to stay below the interval of the caller.
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The ping used for every check. One instance for all checks on purpose, <see cref="Ping"/> only
    /// refuses a second call while the first one is still running, and the checks run one after another.
    /// </summary>
    private readonly Ping ping = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectionChecker"/> class using
    /// <see cref="DefaultHost"/> and <see cref="DefaultTimeout"/>.
    /// </summary>
    public ConnectionChecker() : this(DefaultHost, DefaultTimeout)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectionChecker"/> class.
    /// </summary>
    /// <param name="host">The host to ping.</param>
    /// <param name="timeout">The time to wait for a ping reply.</param>
    public ConnectionChecker(string host, TimeSpan timeout)
    {
        this.Host = host;
        this.Timeout = timeout;
    }

    /// <inheritdoc cref="IConnectionChecker"/>
    /// <seealso cref="IConnectionChecker"/>
    public string Host { get; }

    /// <inheritdoc cref="IConnectionChecker"/>
    /// <seealso cref="IConnectionChecker"/>
    public TimeSpan Timeout { get; }

    /// <inheritdoc cref="IConnectionChecker"/>
    /// <seealso cref="IConnectionChecker"/>
    public bool IsConnected()
    {
        try
        {
            // Sent by host name and not by IPAddress, which is what forces the millisecond overload here,
            // the TimeSpan one only exists for an already resolved address.
            return this.ping.Send(this.Host, (int)this.Timeout.TotalMilliseconds).Status == IPStatus.Success;
        }
        catch
        {
            // Anything that keeps the ping from producing a reply counts as not connected: no network
            // at all, a host name that does not resolve or a host that is not an address in the first place.
            return false;
        }
    }

    /// <inheritdoc cref="IDisposable"/>
    /// <seealso cref="IDisposable"/>
    public void Dispose()
    {
        this.ping.Dispose();
        GC.SuppressFinalize(this);
    }
}
