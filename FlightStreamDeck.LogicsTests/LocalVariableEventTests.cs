using System.Collections.Generic;
using System.Threading.Tasks;

namespace FlightStreamDeck.Logics.Tests;

[TestClass]
public class LocalVariableEventTests
{
    [DataTestMethod]
    [DataRow("L:SW", 0, 1)]
    [DataRow("L:SW", 1, 0)]
    [DataRow("L:SW", 2, 0)]
    [DataRow(" L:SW = 2 ", 0, 2)]
    [DataRow("L:SW=-1.5", 0, -1.5)]
    [DataRow("L:SW=0,1,2", 1, 2)]
    [DataRow("L:SW=0,1,2", 2, 0)]
    [DataRow("L:SW=0,1,2", 7, 0)]
    [DataRow("L:SW!", 0, 1)]
    [DataRow("L:SW+1", 250, 251)]
    [DataRow("L:SW -100", 5000, 4900)]
    [DataRow("L:SW+0.5", 1, 1.5)]
    [DataRow("L:SW++", 4, 5)]
    public void WritesTheNextValue(string text, double current, double expected)
    {
        Assert.IsTrue(LocalVariableEvent.TryParse(text, out var write));
        Assert.AreEqual("L:SW", write.Variable.variableName);
        Assert.AreEqual(expected, write.GetNext(current));
    }

    [DataTestMethod]
    [DataRow("TOGGLE_NAV_LIGHTS")]
    [DataRow("L:")]
    [DataRow("L:SW=")]
    [DataRow("L:SW=on")]
    [DataRow("L:SW+0")]
    [DataRow(null)]
    public void LeavesOtherTextAlone(string? text) => Assert.IsFalse(LocalVariableEvent.TryParse(text, out _));

    [TestMethod]
    public void TheManagerWritesInsteadOfSendingAnEvent()
    {
        var variable = new SimVarRegistration("L:SW", "number");
        var connector = new Mock<IFlightConnector>();
        connector.Setup(o => o.RecentValues).Returns(new Dictionary<SimVarRegistration, double> { [variable] = 1 });
        connector.Setup(o => o.SetSimValue(It.IsAny<SimVarRegistration>(), It.IsAny<double>())).Returns(true);
        var manager = new SimEventManager(new LoggerFactory().CreateLogger<SimEventManager>(), connector.Object);

        Assert.IsNull(manager.RegisterEvent("L:SW"));
        Assert.IsTrue(manager.Trigger("L:SW"));

        connector.Verify(o => o.SetSimValue(variable, 0), Times.Once);
        connector.Verify(o => o.RegisterToggleEvent(It.IsAny<System.Enum>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task AKnobKeepsCountingAndAButtonLetsGo()
    {
        var variable = new SimVarRegistration("L:SW", "number");
        var written = new List<double>();
        var connector = new Mock<IFlightConnector>();
        connector.Setup(o => o.RecentValues).Returns(new Dictionary<SimVarRegistration, double> { [variable] = 10 });
        connector.Setup(o => o.SetSimValue(variable, It.IsAny<double>())).Callback((SimVarRegistration _, double value) => { lock (written) written.Add(value); }).Returns(true);
        var manager = new SimEventManager(new LoggerFactory().CreateLogger<SimEventManager>(), connector.Object);

        // The sim still says 10 for all of these
        manager.Trigger("L:SW+1");
        manager.Trigger("L:SW+1");
        manager.Trigger("L:SW-1");
        manager.Trigger("L:SW++");
        await Task.Delay(LocalVariableEvent.PushMilliseconds + 300);

        CollectionAssert.AreEqual(new double[] { 11, 12, 11, 12, 13 }, written);
    }

    [TestMethod]
    public void AKeyDoesNotGuessWhenTheValueIsUnknown()
    {
        var connector = new Mock<IFlightConnector>();
        connector.Setup(o => o.RecentValues).Returns(new Dictionary<SimVarRegistration, double>());
        var manager = new SimEventManager(new LoggerFactory().CreateLogger<SimEventManager>(), connector.Object);

        Assert.IsFalse(manager.Trigger("L:SW"));
        connector.Verify(o => o.SetSimValue(It.IsAny<SimVarRegistration>(), It.IsAny<double>()), Times.Never);
    }
}
