using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ExpandWorld.Prefab;
using NUnit.Framework;
using Service;

namespace ExpandWorldPrefabs.Tests;

[NonParallelizable]
public class CommandTests
{
  [Test]
  public void CallbackAndThrownErrorsUseSameLogAndDoNotStopNextCommand()
  {
    var api = typeof(ServerDevcommands).GetProperty("RunCommand", BindingFlags.Static | BindingFlags.NonPublic)!;
    var logger = typeof(Log).GetField("Logger", BindingFlags.Static | BindingFlags.NonPublic)!;
    var previousApi = api.GetValue(null);
    var previousLogger = logger.GetValue(null);
    var messages = new List<string>();
    var executed = new List<string>();
    var source = new ManualLogSource("CommandTests");
    source.LogEvent += (_, e) => messages.Add(e.Data.ToString()!);
    Action<string, Action<Exception>> run = (command, onError) =>
    {
      executed.Add(command);
      if (command == "callback") onError(new InvalidOperationException("test failure"));
      if (command == "throw") throw new InvalidOperationException("test failure");
    };
    try
    {
      Log.Init(source);
      api.SetValue(null, run);
      Commands.Run(["callback", "throw", "success"]);
      Assert.That(executed, Is.EqualTo(new[] { "callback", "throw", "success" }));
      Assert.That(messages, Is.EqualTo(new[]
      {
        "Failed to run command: callback. Reason: test failure",
        "Failed to run command: throw. Reason: test failure"
      }));
    }
    finally
    {
      api.SetValue(null, previousApi);
      logger.SetValue(null, previousLogger);
    }
  }
}
