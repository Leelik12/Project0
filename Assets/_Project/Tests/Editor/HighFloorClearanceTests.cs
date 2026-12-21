using NUnit.Framework;
using P = HighFloorClearance.Phase;
using S = HighFloorClearance.Station;

public sealed class HighFloorClearanceTests
{
    [Test]
    public void OfficeUsesARealCredentialBeforeDispatch()
    {
        Assert.That(HighFloorClearance.TryAdvance(P.Choose, S.CorporateReader, out var route), Is.True);
        Assert.That(route, Is.EqualTo(P.DispatchCorporate));
        Assert.That(HighFloorClearance.TryAdvance(route, S.Dispatch, out var done), Is.True);
        Assert.That(done, Is.EqualTo(P.Done));
    }

    [Test]
    public void StaffMustRestorePowerBeforeUsingTheSameExit()
    {
        Assert.That(HighFloorClearance.TryAdvance(P.Choose, S.StaffManifest, out var permit), Is.True);
        Assert.That(permit, Is.EqualTo(P.StaffPower));
        Assert.That(HighFloorClearance.TryAdvance(permit, S.Dispatch, out var held), Is.False);
        Assert.That(held, Is.EqualTo(permit));
        Assert.That(HighFloorClearance.TryAdvance(permit, S.StaffPower, out var power), Is.True);
        Assert.That(power, Is.EqualTo(P.DispatchStaff));
        Assert.That(HighFloorClearance.TryAdvance(power, S.Dispatch, out var done), Is.True);
        Assert.That(done, Is.EqualTo(P.Done));
    }

    [TestCase(P.Choose, S.Dispatch)]
    [TestCase(P.Choose, S.StaffPower)]
    [TestCase(P.StaffPower, S.CorporateReader)]
    [TestCase(P.StaffPower, S.StaffManifest)]
    [TestCase(P.DispatchCorporate, S.StaffManifest)]
    [TestCase(P.DispatchCorporate, S.CorporateReader)]
    [TestCase(P.DispatchStaff, S.StaffPower)]
    [TestCase(P.Done, S.Dispatch)]
    public void CannotBypassCredentialSwitchRoutesDuplicateStockOrDispatchTwice(P phase, S input)
    {
        Assert.That(HighFloorClearance.TryAdvance(phase, input, out var unchanged), Is.False);
        Assert.That(unchanged, Is.EqualTo(phase));
    }
}