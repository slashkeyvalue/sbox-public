using System.Collections.Generic;
using System.Linq;
using Sandbox.Diagnostics;

namespace BorealisTests;

/// <summary>
/// The dev tools' GPU passes on Borealis.Vulkan: its timed lists at the top, each pass under the list or pass it ran inside,
/// and a name repeated in a frame (each view's prepass) kept apart by its occurrence.
/// </summary>
[TestClass]
public class GpuProfilerRowsTests
{
	[TestMethod]
	public void PassesNestUnderTheListsTheyRanIn()
	{
		var scopes = new List<GpuProfilerStats.GpuScope>
		{
			new( "Depth Prepass", false, 1.2, 1.5 ),
			new( "Borealis frame", true, 1.0, 2.0 ),
			new( "Engine block", true, 0.0, 0.5 ),
			new( "Opaque Forward", false, 1.5, 1.9 ),
			new( "GPU-driven cull", false, 1.5, 1.6 ),
			new( "Depth Prepass", false, 2.2, 2.4 ),
			new( "Borealis segment", true, 2.1, 2.5 ),
		};

		var rows = new List<GpuProfilerStats.Row>();
		GpuProfilerStats.BuildRows( scopes, rows, new List<int>(), new Dictionary<string, int>() );

		string[] names = ["Engine block", "Borealis frame", "Depth Prepass", "Opaque Forward", "GPU-driven cull", "Borealis segment", "Depth Prepass"];
		int[] parents = [-1, -1, 1, 1, 3, -1, 5];
		CollectionAssert.AreEqual( names, rows.Select( r => r.Name ).ToArray() );
		CollectionAssert.AreEqual( parents, rows.Select( r => r.Parent ).ToArray() );
		Assert.AreNotEqual( rows[2].StableId, rows[6].StableId, "each view's prepass is its own row" );
		Assert.AreEqual( 0.3f, rows[2].Duration, 1e-4f );
	}

	/// <summary>
	/// A row's own time is what the rows directly under it don't cover: a pass with a cull inside keeps the rest, steps that
	/// overlap come off once, and what's inside a step comes off the step alone.
	/// </summary>
	[TestMethod]
	public void OwnTimesLeaveOutWhatRanInside()
	{
		var scopes = new List<GpuProfilerStats.GpuScope>
		{
			new( "Borealis segment", true, 0.0, 10.0 ),
			new( "Opaque Forward", false, 1.0, 9.0 ),
			new( "GPU-driven cull", false, 1.0, 2.0 ),
			new( "Hi-Z build", false, 1.5, 3.0 ),
			new( "Light binning", false, 4.0, 5.0 ),
			new( "Cluster bounds", false, 4.25, 4.5 ),
			new( "Engine block", true, 10.0, 12.0 ),
		};

		var rows = new List<GpuProfilerStats.Row>();
		GpuProfilerStats.BuildRows( scopes, rows, new List<int>(), new Dictionary<string, int>() );

		float Own( string name ) => rows.Single( r => r.Name == name ).Own;
		Assert.AreEqual( 2.0f, Own( "Borealis segment" ), 1e-4f );
		Assert.AreEqual( 5.0f, Own( "Opaque Forward" ), 1e-4f );
		Assert.AreEqual( 0.75f, Own( "Light binning" ), 1e-4f );
		Assert.AreEqual( 2.0f, Own( "Engine block" ), 1e-4f );
		Assert.AreEqual( 8.0f, rows.Single( r => r.Name == "Opaque Forward" ).Duration, 1e-4f );
	}

	/// <summary>Where nothing overlaps, own times add up to the time the lists took.</summary>
	[TestMethod]
	public void OwnTimesAddUpToTheLists()
	{
		var scopes = new List<GpuProfilerStats.GpuScope>
		{
			new( "Borealis segment", true, 0.0, 6.0 ),
			new( "Opaque Forward", false, 0.1, 5.9 ),
			new( "GPU-driven cull", false, 0.1, 0.4 ),
			new( "Light binning", false, 0.4, 0.6 ),
			new( "Engine block", true, 6.0, 7.5 ),
			new( "Copy to swap chain", false, 6.2, 6.5 ),
		};

		var rows = new List<GpuProfilerStats.Row>();
		GpuProfilerStats.BuildRows( scopes, rows, new List<int>(), new Dictionary<string, int>() );
		Assert.AreEqual( 7.5f, rows.Sum( r => r.Own ), 1e-4f );
	}
}
