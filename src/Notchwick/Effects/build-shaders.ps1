# Compiles the .hlsl files here to the .ps files the app embeds, with the compiler that is part of Windows.
# Run it after changing a shader; the .ps files are committed, so a normal build does not need it.
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ShaderCompiler
{
    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBlob { [PreserveSig] IntPtr Pointer(); [PreserveSig] UIntPtr Size(); }

    [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
    static extern int D3DCompile(byte[] source, UIntPtr size, string name, IntPtr defines, IntPtr include,
        string entry, string target, uint flags1, uint flags2, out IBlob code, out IBlob errors);

    static byte[] Bytes(IBlob blob)
    {
        var bytes = new byte[(int)blob.Size()];
        Marshal.Copy(blob.Pointer(), bytes, 0, bytes.Length);
        return bytes;
    }

    public static byte[] Compile(byte[] source, string name)
    {
        IBlob code, errors;
        const uint OptimizationLevel3 = 1 << 15;
        var result = D3DCompile(source, (UIntPtr)source.Length, name, IntPtr.Zero, IntPtr.Zero, "main", "ps_3_0",
            OptimizationLevel3, 0, out code, out errors);
        if (result < 0) throw new Exception(errors == null ? "0x" + result.ToString("X8") : System.Text.Encoding.ASCII.GetString(Bytes(errors)));
        return Bytes(code);
    }
}
'@
foreach ($file in Get-ChildItem $PSScriptRoot -Filter *.hlsl) {
    $code = [ShaderCompiler]::Compile([IO.File]::ReadAllBytes($file.FullName), $file.Name)
    [IO.File]::WriteAllBytes([IO.Path]::ChangeExtension($file.FullName, '.ps'), $code)
    "$($file.BaseName).ps: $($code.Length) bytes"
}
