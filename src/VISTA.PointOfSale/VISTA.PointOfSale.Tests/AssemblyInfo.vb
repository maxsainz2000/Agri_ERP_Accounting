Option Strict On
Option Explicit On
Option Compare Binary

Imports Xunit
Imports Xunit.Abstractions
Imports Xunit.Sdk

<Assembly: CollectionBehavior(DisableTestParallelization:=True)>
<Assembly: TestCollectionOrderer("VISTA.PointOfSale.Tests.PosTestCollectionOrderer", "VISTA.PointOfSale.Tests")>

''' <summary>
''' Ensures PosDbContractTests runs on the clean vista_test database before SessionContext/PosCujTests.
''' </summary>
Public NotInheritable Class PosTestCollectionOrderer
    Implements ITestCollectionOrderer

    Public Function OrderTestCollections(testCollections As IEnumerable(Of ITestCollection)) As IEnumerable(Of ITestCollection) Implements ITestCollectionOrderer.OrderTestCollections
        Return testCollections.OrderBy(Function(c) If(c.DisplayName.Contains("PosDbContractTests", StringComparison.Ordinal), 0, 1)).
                               ThenBy(Function(c) c.DisplayName, StringComparer.Ordinal)
    End Function
End Class
