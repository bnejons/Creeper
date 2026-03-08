using System.Collections.Generic;

namespace Creeper.Core;

public sealed class BoardDefinition
{
    public int HoleCount = 45;
    public int OctagonCount = 32;

    // hole -> adjacent holes (orth/vert only)
    public List<int>[] Adjacent = System.Array.Empty<List<int>>();

    // hole -> diagonal jumps (toHole, overOctagon, overIsHomeBase)
    public List<DiagJump>[] DiagJumps = System.Array.Empty<List<DiagJump>>();

    // hole -> capture jumps (toHole, overHole)
    public List<CaptureJump>[] CaptureJumps = System.Array.Empty<List<CaptureJump>>();

    // octagon -> adjacent octagons (orth only)
    public List<int>[] OctAdj = System.Array.Empty<List<int>>();

    // each player has two home bases; each home base “touches” certain octagons
    public int[][] PlayerHomeBases = new int[2][] { new int[2], new int[2] };
    public List<int>[] HomeBaseTouchesOctagons = System.Array.Empty<List<int>>();

    public readonly record struct DiagJump(int ToHoleId, int OverOctagonId, bool OverIsHomeBase);
    public readonly record struct CaptureJump(int ToHoleId, int OverHoleId);

    public static BoardDefinition CreateEmpty(int holeCount, int octagonCount, int homeBaseCount)
    {
        var b = new BoardDefinition
        {
            HoleCount = holeCount,
            OctagonCount = octagonCount,
            Adjacent = new List<int>[holeCount],
            DiagJumps = new List<DiagJump>[holeCount],
            CaptureJumps = new List<CaptureJump>[holeCount],
            OctAdj = new List<int>[octagonCount],
            HomeBaseTouchesOctagons = new List<int>[homeBaseCount],
        };

        for (int i = 0; i < holeCount; i++)
        {
            b.Adjacent[i] = new List<int>();
            b.DiagJumps[i] = new List<DiagJump>();
            b.CaptureJumps[i] = new List<CaptureJump>();
        }
        for (int i = 0; i < octagonCount; i++) b.OctAdj[i] = new List<int>();
        for (int i = 0; i < homeBaseCount; i++) b.HomeBaseTouchesOctagons[i] = new List<int>();
        return b;
    }
}
