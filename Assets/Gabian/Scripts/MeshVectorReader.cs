using System;using System.Runtime.InteropServices;using UnityEngine;
namespace GabianStyle {
// Prepared Marseille buffers store tightly packed little-endian floats.
public static class MeshVectorReader {
 static int Take(byte[] data,ref int offset,int bytes){if(offset<0||bytes<0||offset>data.Length-bytes)throw new ArgumentException("Maillage Marseille tronqué");int start=offset;offset+=bytes;return start;}
 public static int Count(byte[] data,ref int offset){int start=Take(data,ref offset,4);int count=BitConverter.ToInt32(data,start);if(!BitConverter.IsLittleEndian)count=System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(count);if(count<0||count%3!=0)throw new ArgumentException("Nombre de sommets Marseille invalide");return count;}
 public static Vector3[] Positions(byte[] data,ref int offset,int count){int start=Take(data,ref offset,checked(count*12));var result=new Vector3[count];if(!BitConverter.IsLittleEndian)throw new PlatformNotSupportedException("Maillages préparés en little-endian");MemoryMarshal.Cast<byte,Vector3>(data.AsSpan(start,count*12)).CopyTo(result);for(int i=0;i<count;i++)result[i].z=-result[i].z;return result;}
 public static Vector2[] Uv(byte[] data,ref int offset,int count){int start=Take(data,ref offset,checked(count*8));var result=new Vector2[count];if(!BitConverter.IsLittleEndian)throw new PlatformNotSupportedException("Maillages préparés en little-endian");MemoryMarshal.Cast<byte,Vector2>(data.AsSpan(start,count*8)).CopyTo(result);return result;}
}
}
