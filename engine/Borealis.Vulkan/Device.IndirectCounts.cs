namespace Borealis.Vulkan;

public sealed partial class Device
{
	// VK_DRIVER_ID_MESA_LLVMPIPE: Lavapipe
	const uint MesaLlvmpipe = 13;

	// VK_DRIVER_ID_MESA_KOSMICKRISP: Mesa's Vulkan on Metal, the macOS driver s&box ships (bin/osxarm64)
	const uint MesaKosmicKrisp = 28;

	/// <summary>
	/// KosmicKrisp encodes one Metal indirect draw per possible draw. Recording and execution costs scale with
	/// maxDrawCount.
	/// </summary>
	static bool UnrollsCountedDraws( uint driverId ) => OperatingSystem.IsMacOS() && driverId == MesaKosmicKrisp;

	/// <summary>KosmicKrisp runs on Apple GPUs, which are tile-based.</summary>
	static bool RendersInTiles( uint driverId ) => OperatingSystem.IsMacOS() && driverId == MesaKosmicKrisp;

	/// <summary>
	/// KosmicKrisp on macOS Metal 4 hangs the command queue (<c>MTL_COMMAND_QUEUE_ERROR_TIMEOUT</c> /
	/// <c>VK_ERROR_DEVICE_LOST</c>) on multisampled fragment passes with discard/bindless lowering (standard surface
	/// draws and UI filters at 2x/4x MSAA). Keep color targets single-sampled until the driver fixes MSAA;
	/// <c>BOREALIS_KOSMICKRISP_MSAA=1</c> opts back in for driver testing.
	/// </summary>
	internal static bool DisablesMsaa( uint driverId ) => OperatingSystem.IsMacOS() && driverId == MesaKosmicKrisp
		&& Environment.GetEnvironmentVariable( "BOREALIS_KOSMICKRISP_MSAA" ) != "1";

	/// <summary>
	/// Animated cutouts (foliage in wind) fail the forward pass's equal depth test against their prepass on KosmicKrisp and
	/// leave holes. Marking vertex positions (<see cref="SpirvInvariance"/>) stops it; most likely the Metal compiler rounds
	/// the same position differently in each pipeline. <c>BOREALIS_INVARIANT_POSITIONS=0</c> or <c>=1</c> overrides it.
	/// </summary>
	static bool WantsInvariantPositions( uint driverId ) => Environment.GetEnvironmentVariable( "BOREALIS_INVARIANT_POSITIONS" ) switch
	{
		"0" => false,
		"1" => true,
		_ => OperatingSystem.IsMacOS() && driverId == MesaKosmicKrisp
	};

	bool invariantPositions;

	/// <summary>Number of entries in <see cref="IndirectCounts"/>.</summary>
	internal const int IndirectCountWords = 1 << 16;

	/// <summary>
	/// Where plain indirect draws are issued as counted ones (<see cref="CommandList.DrawIndirect"/>,
	/// <see cref="CommandList.DrawIndexedIndirect"/>), the counts they read: word i holds i. Invalid elsewhere.
	/// </summary>
	// Lavapipe can reuse the previous counted draw's count buffer for a plain indirect draw.
	// Issue counted draws with an explicit count to avoid inheriting that state.
	internal BufferHandle IndirectCounts { get; private set; }

	void CreateIndirectCounts( uint driverId, bool drawIndirectCount )
	{
		if ( driverId != MesaLlvmpipe || !drawIndirectCount ) return;

		var counts = new uint[IndirectCountWords];
		for ( int i = 0; i < counts.Length; i++ ) counts[i] = (uint)i;
		IndirectCounts = CreateBuffer( new BufferInfo { Size = counts.Length * 4L, Usage = BufferUsage.Indirect, Memory = MemoryLocation.Upload, Name = "Indirect draw counts" } );
		WriteBuffer<uint>( IndirectCounts, counts );
	}
}
