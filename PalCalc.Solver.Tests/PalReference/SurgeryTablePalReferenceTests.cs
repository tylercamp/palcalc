using PalCalc.Model;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.PalReference.Properties;
using PalCalc.Solver.Processing.Attacks;

namespace PalCalc.Solver.Tests.PalReference;

[TestClass]
public class SurgeryTablePalReferenceTests
{
    [TestMethod]
    public void NestedSurgery_CountsEachOperationOnce()
    {
        var passives = SolverTestScenario.DB.SurgeryPassiveSkills
            .Where(passive => passive.SurgeryCost > 0)
            .Take(2)
            .ToArray();
        var input = new OwnedPalReference(
            SolverTestScenario.Owned("Katress", PalGender.MALE),
            effectivePassives: [],
            effectiveIVs: new IV_Set(),
            attackProfile: AttackProfile.Inactive
        );
        var first = new AddPassiveSurgeryOperation(passives[0]);
        var second = new AddPassiveSurgeryOperation(passives[1]);

        var combined = new SurgeryTablePalReference(input, [first, second]);
        var nested = new SurgeryTablePalReference(
            new SurgeryTablePalReference(input, [first]),
            [second]
        );

        Assert.AreSame(input, nested.Input);
        CollectionAssert.AreEqual(combined.Operations, nested.Operations);
        Assert.AreEqual(first.GoldCost + second.GoldCost, combined.TotalCost);
        Assert.AreEqual(combined.TotalCost, nested.TotalCost);
    }

    [TestMethod]
    public void ReplacePassive_RemovesThePassiveFromEachIndependentOrdering()
    {
        var swift = "Swift".ToStandardPassive(SolverTestScenario.DB);
        var runner = "Runner".ToStandardPassive(SolverTestScenario.DB);
        var artisan = "Artisan".ToStandardPassive(SolverTestScenario.DB);
        var serious = "Serious".ToStandardPassive(SolverTestScenario.DB);
        var workSlave = "Work Slave".ToStandardPassive(SolverTestScenario.DB);
        var owned = SolverTestScenario.Owned(
            "Katress",
            PalGender.MALE,
            [runner, swift, artisan, serious]
        );
        var input = new OwnedPalReference(
            owned,
            effectivePassives: [swift, runner, artisan, serious],
            effectiveIVs: new IV_Set(),
            attackProfile: AttackProfile.Inactive
        );

        var result = new SurgeryTablePalReference(
            input,
            [new ReplacePassiveSurgeryOperation(swift, workSlave)]
        );

        CollectionAssert.AreEqual(
            new[] { runner, artisan, serious, workSlave },
            result.ActualPassives
        );
        CollectionAssert.AreEqual(
            new[] { runner, artisan, serious, workSlave },
            result.EffectivePassives
        );
    }
}
