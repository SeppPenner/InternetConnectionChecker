// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConnectionCheckerTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="ConnectionChecker" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace InternetConnectionChecker.Tests;

/// <summary>
/// A class to test the <see cref="ConnectionChecker"/> class.
/// </summary>
[TestClass]
public class ConnectionCheckerTests
{
    /// <summary>
    /// The host that answers a ping without any network at all.
    /// </summary>
    private const string LoopbackHost = "127.0.0.1";

    /// <summary>
    /// An address out of TEST-NET-1 (RFC 5737). Reserved for documentation and never routed, so a ping
    /// to it either times out or is answered as unreachable, but it never succeeds.
    /// </summary>
    private const string UnroutableHost = "192.0.2.1";

    /// <summary>
    /// The timeout used by the tests that expect a reply.
    /// </summary>
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The timeout used by the tests that expect no reply, short enough to keep the test run quick.
    /// </summary>
    private static readonly TimeSpan NoReplyTimeout = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Checks whether a host that answers is reported as connected. Uses the loopback address so that
    /// the test does not depend on the machine having internet access.
    /// </summary>
    [TestMethod]
    public void IsConnectedReturnsTrueForAHostThatAnswers()
    {
        using var connectionChecker = new ConnectionChecker(LoopbackHost, ReplyTimeout);

        Assert.IsTrue(connectionChecker.IsConnected());
    }

    /// <summary>
    /// Checks whether a host that cannot answer is reported as not connected. This is the regression
    /// test for the check up to version 1.0.7.0, which threw away the result of the ping and reported
    /// every host as connected.
    /// </summary>
    [TestMethod]
    public void IsConnectedReturnsFalseForAnUnroutableAddress()
    {
        using var connectionChecker = new ConnectionChecker(UnroutableHost, NoReplyTimeout);

        Assert.IsFalse(connectionChecker.IsConnected());
    }

    /// <summary>
    /// Checks whether an exception out of the ping ends up as not connected instead of leaving the
    /// worker loop. An empty host is the case that throws without touching the network.
    /// </summary>
    [TestMethod]
    public void IsConnectedReturnsFalseForAnEmptyHost()
    {
        using var connectionChecker = new ConnectionChecker(string.Empty, NoReplyTimeout);

        Assert.IsFalse(connectionChecker.IsConnected());
    }

    /// <summary>
    /// Checks whether the reused ping survives being used again, which is what the worker loop does
    /// once per second.
    /// </summary>
    [TestMethod]
    public void IsConnectedCanBeCalledSeveralTimes()
    {
        using var connectionChecker = new ConnectionChecker(LoopbackHost, ReplyTimeout);

        Assert.IsTrue(connectionChecker.IsConnected());
        Assert.IsTrue(connectionChecker.IsConnected());
        Assert.IsTrue(connectionChecker.IsConnected());
    }

    /// <summary>
    /// Checks whether the parameterless constructor keeps pinging the public DNS server with the
    /// timeout the application relies on. Both values are part of the behaviour, not an implementation
    /// detail.
    /// </summary>
    [TestMethod]
    public void TheParameterlessConstructorUsesThePublicDnsServer()
    {
        using var connectionChecker = new ConnectionChecker();

        Assert.AreEqual("8.8.8.8", connectionChecker.Host);
        Assert.AreEqual(TimeSpan.FromSeconds(2), connectionChecker.Timeout);
        Assert.AreEqual(ConnectionChecker.DefaultHost, connectionChecker.Host);
        Assert.AreEqual(ConnectionChecker.DefaultTimeout, connectionChecker.Timeout);
    }

    /// <summary>
    /// Checks whether the host and the timeout given to the constructor are the ones that are used.
    /// </summary>
    [TestMethod]
    public void TheConstructorKeepsTheGivenHostAndTimeout()
    {
        using var connectionChecker = new ConnectionChecker(UnroutableHost, NoReplyTimeout);

        Assert.AreEqual(UnroutableHost, connectionChecker.Host);
        Assert.AreEqual(NoReplyTimeout, connectionChecker.Timeout);
    }
}
