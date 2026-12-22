# Run VrBaseline.Tests.EditMode via Unity_RunCommand

Proven runner. Pass it as `Code` unchanged. To run one class, add `groupNames = new[] { "^VrBaseline\\.Tests\\.Behaviours\\.LinkTests\\." }` (regex on the full test name) to the `Filter`.

```csharp
using UnityEngine;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;

internal class CommandScript : IRunCommand, ICallbacks
{
    ExecutionResult R;
    public void RunStarted(ITestAdaptor t) {}
    public void TestStarted(ITestAdaptor t) {}
    public void TestFinished(ITestResultAdaptor r) {}
    public void RunFinished(ITestResultAdaptor res)
    {
        int p = 0, f = 0, s = 0; var sb = new System.Text.StringBuilder();
        Walk(res, ref p, ref f, ref s, sb);
        R.Log("pass={0} fail={1} skip={2} {3}", p, f, s, sb.ToString());
    }
    static void Walk(ITestResultAdaptor n, ref int p, ref int f, ref int s, System.Text.StringBuilder sb)
    {
        if (!n.HasChildren)
        {
            if (n.TestStatus == TestStatus.Passed) p++;
            else if (n.TestStatus == TestStatus.Failed) { f++; sb.Append("\nFAIL " + n.FullName + ": " + n.Message); }
            else s++;
            return;
        }
        foreach (var c in n.Children) Walk(c, ref p, ref f, ref s, sb);
    }
    public void Execute(ExecutionResult result)
    {
        R = result;
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(this);
        var filter = new Filter { testMode = TestMode.EditMode, assemblyNames = new[] { "VrBaseline.Tests.EditMode" } };
        api.Execute(new ExecutionSettings(filter) { runSynchronously = true });
        api.UnregisterCallbacks(this);
    }
}
```

Expected output: `pass=[N] fail=[0] skip=[0]`. A full run also logs the "needs a newer version of the platform" warning and therefore reports `success:false`; both are normal.
