#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Lathe;
using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;
using Content.Shared.Research.TechnologyDisk.Components;
using Content.Shared.Research.Components;

namespace Content.IntegrationTests.Tests;

public sealed class ResearchTest : GameTest
{
    [SidedDependency(Side.Server)] private SharedLatheSystem _sLatheSystem = null!;

    [Test]
    [RunOnSide(Side.Server)]
    public async Task DisciplineValidTierPrerequisitesTest()
    {
        var allTechs = SProtoMan.EnumeratePrototypes<TechnologyPrototype>().ToList();
        var disciplines = SProtoMan.EnumeratePrototypes<TechDisciplinePrototype>().ToDictionary(p => p.ID, p => p);

        using var scope = Assert.EnterMultipleScope();

        foreach (var tech in allTechs)
        {
            var discipline = disciplines[tech.Discipline];

            // Tier 1 techs don't have prerequisites
            if (tech.Tier == 1)
                continue;

            Assert.That(tech.Tier, Is.GreaterThan(0), $"Technology {tech} has invalid tier {tech.Tier}.");
            Assert.That(discipline.TierPrerequisites.ContainsKey(tech.Tier),
                $"Discipline {discipline.ID} does not have a {nameof(TechDisciplinePrototype.TierPrerequisites)} definition for tier {tech.Tier}");
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    public async Task AllTechPrintableTest()
    {
        var lathes = Pair.GetPrototypesWithComponent<LatheComponent>();
        var latheTechs = new HashSet<ProtoId<LatheRecipePrototype>>();
        foreach (var (proto, latheComp) in lathes)
        {
            _sLatheSystem.AddRecipesFromPacks(latheTechs, latheComp.DynamicPacks);

            if (proto.TryComp<EmagLatheRecipesComponent>(out var emag, SEntMan.ComponentFactory))
                _sLatheSystem.AddRecipesFromPacks(latheTechs, emag.EmagDynamicPacks);
        }

        using (Assert.EnterMultipleScope())
        {
            // check that every recipe a tech adds can be made on some lathe
            var unlockedTechs = new HashSet<ProtoId<LatheRecipePrototype>>();
            foreach (var tech in SProtoMan.EnumeratePrototypes<TechnologyPrototype>())
            {
                unlockedTechs.UnionWith(tech.RecipeUnlocks);
                foreach (var recipe in tech.RecipeUnlocks)
                {
                    Assert.That(latheTechs, Does.Contain(recipe),
                        $"Recipe '{recipe}' from tech '{tech.ID}' cannot be unlocked on any lathes.");
                }
            }
                // Mono: Tech Disk Check.
                var techDiskRecipes = new HashSet<ProtoId<LatheRecipePrototype>>();
                foreach (var proto in allEnts)
                {
                    if (proto.Abstract)
                        continue;

                    if (pair.IsTestPrototype(proto))
                        continue;

                    if (proto.TryGetComponent<TechnologyDiskComponent>(out var techDisk, compFact) && techDisk.Recipes != null)
                        techDiskRecipes.UnionWith(techDisk.Recipes);

                    if (proto.TryGetComponent<BlueprintComponent>(out var blueprint, compFact) && blueprint.ProvidedRecipes != null)
                        techDiskRecipes.UnionWith(blueprint.ProvidedRecipes);

            }

                unlockedTechs.UnionWith(techDiskRecipes);
                // now check that every dynamic recipe a lathe lists can be unlocked
                // mono: or has a tech disk recipe or blueprint recipe
            foreach (var recipe in latheTechs)
            {
                Assert.That(unlockedTechs, Does.Contain(recipe),
                    $"Recipe '{recipe}' is dynamic on a lathe but cannot be unlocked by research, tech disk, or blueprint.");
            }
        }
    }
}
