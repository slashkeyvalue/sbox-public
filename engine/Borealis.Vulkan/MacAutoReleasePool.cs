using System.Runtime.InteropServices;

namespace Borealis.Vulkan;

/// <summary>
/// Drains Objective-C autoreleased Metal objects (such as <c>CAMetalDrawable</c> / <c>IOSurface</c> and
/// <c>MTLCommandBuffer</c>) allocated by Vulkan-on-Metal drivers on macOS threads without an AppKit run loop.
/// No-op on non-macOS platforms.
/// </summary>
internal readonly ref struct MacAutoReleasePool
{
	const string ObjC = "/usr/lib/libobjc.A.dylib";

	[DllImport( ObjC )] static extern nint objc_autoreleasePoolPush();
	[DllImport( ObjC )] static extern void objc_autoreleasePoolPop( nint pool );

	readonly nint pool;

	MacAutoReleasePool( nint pool ) => this.pool = pool;

	public static MacAutoReleasePool Enter() => OperatingSystem.IsMacOS() ? new( objc_autoreleasePoolPush() ) : default;

	public void Dispose()
	{
		if ( pool != 0 ) objc_autoreleasePoolPop( pool );
	}
}
