using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;

using TripCurrency.Api;
using TripCurrency.Client;
using TripCurrency.Contracts;
using TripCurrency.Logic;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

using Assembly = System.Reflection.Assembly;

namespace TripCurrency.Architecture.Tests;

/// <summary>
/// Project references already stop the worst layering mistakes at compile time. These tests close the
/// gaps that references cannot see: a FrameworkReference to ASP.NET Core, a new project reference,
/// or a type that bypasses the converter.
/// </summary>
public class LayerDependencyTests
{
    private static readonly Assembly LogicAssembly = typeof(CurrencyConverter).Assembly;
    private static readonly Assembly ContractsAssembly = typeof(ConversionResponse).Assembly;
    private static readonly Assembly ApiAssembly = typeof(TripCurrencyEndpoints).Assembly;
    private static readonly Assembly ClientAssembly = typeof(App).Assembly;

    private static readonly ArchUnitNET.Domain.Architecture Architecture =
        new ArchLoader().LoadAssemblies(LogicAssembly, ContractsAssembly, ApiAssembly, ClientAssembly).Build();

    private static readonly IObjectProvider<IType> Logic = Types().That().ResideInAssembly(LogicAssembly).As("TripCurrency.Logic");
    private static readonly IObjectProvider<IType> Contracts = Types().That().ResideInAssembly(ContractsAssembly).As("TripCurrency.Contracts");
    private static readonly IObjectProvider<IType> Api = Types().That().ResideInAssembly(ApiAssembly).As("TripCurrency.Api");
    private static readonly IObjectProvider<IType> Client = Types().That().ResideInAssembly(ClientAssembly).As("TripCurrency.Client");

    /// <summary>Types(true) includes referenced types from assemblies that are not loaded, such as ASP.NET Core.</summary>
    private static readonly IObjectProvider<IType> WebStack = Types(true).That()
        .ResideInNamespaceMatching(@"^(Microsoft\.AspNetCore|System\.Net\.Http)(\.|$)")
        .As("ASP.NET Core or System.Net.Http");

    private static readonly IObjectProvider<IType> BinaryFloatingPoint = Types(true).That()
        .HaveFullName("System.Double").Or().HaveFullName("System.Single")
        .As("double or float");

    [Fact]
    public void LogicDoesNotDependOnTheWebStackOrOtherProjects()
    {
        Types().That().Are(Logic).Should().NotDependOnAny(WebStack)
            .AndShould().NotDependOnAny(Api).AndShould().NotDependOnAny(Client).AndShould().NotDependOnAny(Contracts)
            .Because("the domain logic is host-agnostic; the Api maps it to contracts")
            .Check(Architecture);
    }

    [Fact]
    public void ContractsDependOnNothingButTheBaseLibrary()
    {
        Types().That().Are(Contracts).Should().NotDependOnAny(WebStack)
            .AndShould().NotDependOnAny(Logic).AndShould().NotDependOnAny(Api).AndShould().NotDependOnAny(Client)
            .Because("Api and Client share the contracts, so they must stay plain data")
            .Check(Architecture);
    }

    [Fact]
    public void MoneyIsDecimalInLogicAndContracts()
    {
        // A banned-symbols file cannot ban a type in declarations, so this rule lives here.
        Types().That().Are(Logic).Or().Are(Contracts).Should().NotDependOnAny(BinaryFloatingPoint)
            .Because("binary floating point cannot represent amounts like 0.10 exactly; use decimal")
            .Check(Architecture);
    }

    [Fact]
    public void ApiDoesNotUseRateTableDirectly()
    {
        Types().That().Are(Api).Should().NotDependOnAny(typeof(RateTable))
            .Because("the API reads rates only through CurrencyConverter")
            .Check(Architecture);
    }

    [Fact]
    public void ClientDoesNotDependOnApiOrLogic()
    {
        Types().That().Are(Client).Should().NotDependOnAny(Api).AndShould().NotDependOnAny(Logic)
            .Because("the client talks to the API over HTTP only, with the shared contracts")
            .Check(Architecture);
    }
}
