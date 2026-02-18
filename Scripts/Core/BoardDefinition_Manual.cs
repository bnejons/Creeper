using Creeper.Core;

public static class BoardDefinition_Manual
{
    public static BoardDefinition Create()
    {
        var b = BoardDefinition.CreateEmpty(
            holeCount: 45,     
            octagonCount: 32,  
            homeBaseCount: 4
        );

        // Home bases belong to players
        // Player 0 starts on the top-right / bottom-left diagonal.
        // Player 1 starts on the top-left / bottom-right diagonal.
        b.PlayerHomeBases[0] = new[] { 1, 2 };
        b.PlayerHomeBases[1] = new[] { 0, 3 };

        FillAdjacent(b);
        FillDiagJumps(b);
        FillCaptureJumps(b);
        FillOctAdj(b);
        FillHomeBaseTouches(b);

        return b;
    }

    static void FillAdjacent(BoardDefinition b) { 
        AddAdj(b, 0, 1);
        AddAdj(b, 0, 6);
        AddAdj(b, 1, 2);
        AddAdj(b, 1, 7);
        AddAdj(b, 2, 3);
        AddAdj(b, 2, 8);
        AddAdj(b, 3, 4);
        AddAdj(b, 3, 9);
        AddAdj(b, 4, 10);
        AddAdj(b, 5, 6);
        AddAdj(b, 5, 12);
        AddAdj(b, 6, 7);
        AddAdj(b, 6, 13);
        AddAdj(b, 7, 8);   
        AddAdj(b, 7, 14);
        AddAdj(b, 8, 9);
        AddAdj(b, 8, 15);
        AddAdj(b, 9, 10);
        AddAdj(b, 9, 16);
        AddAdj(b, 10, 11);
        AddAdj(b, 10, 17);
        AddAdj(b, 11, 18);
        AddAdj(b, 12, 13);
        AddAdj(b, 12, 19);
        AddAdj(b, 13, 14);
        AddAdj(b, 13, 20);
        AddAdj(b, 14, 15);
        AddAdj(b, 14, 21);
        AddAdj(b, 15, 16);
        AddAdj(b, 15, 22);
        AddAdj(b, 16, 17);
        AddAdj(b, 16, 23);
        AddAdj(b, 17, 18);
        AddAdj(b, 17, 24);
        AddAdj(b, 18, 25);
        AddAdj(b, 19, 20);
        AddAdj(b, 19, 26);
        AddAdj(b, 20, 21);
        AddAdj(b, 20, 27);
        AddAdj(b, 21, 22);
        AddAdj(b, 21, 28);
        AddAdj(b, 22, 23);
        AddAdj(b, 22, 29);
        AddAdj(b, 23, 24);
        AddAdj(b, 23, 30);
        AddAdj(b, 24, 25);
        AddAdj(b, 24, 31);
        AddAdj(b, 25, 32);
        AddAdj(b, 26, 27);
        AddAdj(b, 26, 33);
        AddAdj(b, 27, 28);
        AddAdj(b, 27, 34);
        AddAdj(b, 28, 29);
        AddAdj(b, 28, 35);
        AddAdj(b, 29, 30);
        AddAdj(b, 29, 36);
        AddAdj(b, 30, 31);
        AddAdj(b, 30, 37);
        AddAdj(b, 31, 32);
        AddAdj(b, 31, 38);
        AddAdj(b, 32, 39);
        AddAdj(b, 33, 34);
        AddAdj(b, 34, 35);
        AddAdj(b, 34, 40);
        AddAdj(b, 35, 36);
        AddAdj(b, 35, 41);
        AddAdj(b, 36, 37);
        AddAdj(b, 36, 42);
        AddAdj(b, 37, 38);
        AddAdj(b, 37, 43);
        AddAdj(b, 38, 39);
        AddAdj(b, 38, 44);
        AddAdj(b, 40, 41);
        AddAdj(b, 41, 42);
        AddAdj(b, 42, 43);
        AddAdj(b, 43, 44);

     }
    static void FillDiagJumps(BoardDefinition b) { 
        // Over home base jumps
        AddDiag(b, 0, 5, overOct: -1, overHomeBase: true);
        AddDiag(b, 4, 11, overOct: -1, overHomeBase: true);
        AddDiag(b, 33, 40, overOct: -1, overHomeBase: true);
        AddDiag(b, 39, 44, overOct: -1, overHomeBase: true);
        // Over octagon jumps
        AddDiag(b, 0, 7, overOct: 0, overHomeBase: false);
        AddDiag(b, 1, 6, overOct: 0, overHomeBase: false);
        AddDiag(b, 1, 8, overOct: 1, overHomeBase: false);
        AddDiag(b, 2, 7, overOct: 1, overHomeBase: false);
        AddDiag(b, 2, 9, overOct: 2, overHomeBase: false);
        AddDiag(b, 3, 8, overOct: 2, overHomeBase: false);
        AddDiag(b, 3, 10, overOct: 3, overHomeBase: false);
        AddDiag(b, 4, 9, overOct: 3, overHomeBase: false);
        AddDiag(b, 5, 13, overOct: 4, overHomeBase: false);
        AddDiag(b, 6, 12, overOct: 4, overHomeBase: false);
        AddDiag(b, 6, 14, overOct: 5, overHomeBase: false);
        AddDiag(b, 7, 13, overOct: 5, overHomeBase: false);
        AddDiag(b, 7, 15, overOct: 6, overHomeBase: false);
        AddDiag(b, 8, 14, overOct: 6, overHomeBase: false);
        AddDiag(b, 8, 16, overOct: 7, overHomeBase: false);
        AddDiag(b, 9, 15, overOct: 7, overHomeBase: false);
        AddDiag(b, 9, 17, overOct: 8, overHomeBase: false);
        AddDiag(b, 10, 16, overOct: 8, overHomeBase: false);
        AddDiag(b, 10, 18, overOct: 9, overHomeBase: false);
        AddDiag(b, 11, 17, overOct: 9, overHomeBase: false);
        AddDiag(b, 12, 20, overOct: 10, overHomeBase: false);
        AddDiag(b, 13, 19, overOct: 10, overHomeBase: false);
        AddDiag(b, 13, 21, overOct: 11, overHomeBase: false);
        AddDiag(b, 14, 20, overOct: 11, overHomeBase: false);
        AddDiag(b, 14, 22, overOct: 12, overHomeBase: false);
        AddDiag(b, 15, 21, overOct: 12, overHomeBase: false);
        AddDiag(b, 15, 23, overOct: 13, overHomeBase: false);
        AddDiag(b, 16, 22, overOct: 13, overHomeBase: false);
        AddDiag(b, 16, 24, overOct: 14, overHomeBase: false);
        AddDiag(b, 17, 23, overOct: 14, overHomeBase: false);
        AddDiag(b, 17, 25, overOct: 15, overHomeBase: false);
        AddDiag(b, 18, 24, overOct: 15, overHomeBase: false);
        AddDiag(b, 19, 27, overOct: 16, overHomeBase: false);
        AddDiag(b, 20, 26, overOct: 16, overHomeBase: false);
        AddDiag(b, 20, 28, overOct: 17, overHomeBase: false);
        AddDiag(b, 21, 27, overOct: 17, overHomeBase: false);
        AddDiag(b, 21, 29, overOct: 18, overHomeBase: false);
        AddDiag(b, 22, 28, overOct: 18, overHomeBase: false);
        AddDiag(b, 22, 30, overOct: 19, overHomeBase: false);
        AddDiag(b, 23, 29, overOct: 19, overHomeBase: false);
        AddDiag(b, 23, 31, overOct: 20, overHomeBase: false);
        AddDiag(b, 24, 30, overOct: 20, overHomeBase: false);
        AddDiag(b, 24, 32, overOct: 21, overHomeBase: false);
        AddDiag(b, 25, 31, overOct: 21, overHomeBase: false);
        AddDiag(b, 26, 34, overOct: 22, overHomeBase: false);
        AddDiag(b, 27, 33, overOct: 22, overHomeBase: false);
        AddDiag(b, 27, 35, overOct: 23, overHomeBase: false);
        AddDiag(b, 28, 34, overOct: 23, overHomeBase: false);
        AddDiag(b, 28, 36, overOct: 24, overHomeBase: false);
        AddDiag(b, 29, 35, overOct: 24, overHomeBase: false);
        AddDiag(b, 29, 37, overOct: 25, overHomeBase: false);
        AddDiag(b, 30, 36, overOct: 25, overHomeBase: false);
        AddDiag(b, 30, 38, overOct: 26, overHomeBase: false);
        AddDiag(b, 31, 37, overOct: 26, overHomeBase: false);
        AddDiag(b, 31, 39, overOct: 27, overHomeBase: false);
        AddDiag(b, 32, 38, overOct: 27, overHomeBase: false);
        AddDiag(b, 34, 41, overOct: 28, overHomeBase: false);
        AddDiag(b, 35, 40, overOct: 28, overHomeBase: false);
        AddDiag(b, 35, 42, overOct: 29, overHomeBase: false);
        AddDiag(b, 36, 41, overOct: 29, overHomeBase: false);
        AddDiag(b, 36, 43, overOct: 30, overHomeBase: false);
        AddDiag(b, 37, 42, overOct: 30, overHomeBase: false);
        AddDiag(b, 37, 44, overOct: 31, overHomeBase: false);
        AddDiag(b, 38, 43, overOct: 31, overHomeBase: false);

     }
    static void FillCaptureJumps(BoardDefinition b) { 
        // Vertical captures
        AddCapture(b, from: 5, to: 19, overHole: 12);
        AddCapture(b, from: 12, to: 26, overHole: 19);
        AddCapture(b, from: 19, to: 33, overHole: 26);
        AddCapture(b, from: 0, to: 13, overHole: 6);
        AddCapture(b, from: 6, to: 20, overHole: 13);
        AddCapture(b, from: 13, to: 27, overHole: 20);
        AddCapture(b, from: 20, to: 34, overHole: 27);
        AddCapture(b, from: 27, to: 40, overHole: 34);
        AddCapture(b, from: 1, to: 14, overHole: 7);
        AddCapture(b, from: 7, to: 21, overHole: 14);
        AddCapture(b, from: 14, to: 28, overHole: 21);
        AddCapture(b, from: 21, to: 35, overHole: 28);
        AddCapture(b, from: 28, to: 41, overHole: 35);
        AddCapture(b, from: 2, to: 15, overHole: 8);
        AddCapture(b, from: 8, to: 22, overHole: 15);
        AddCapture(b, from: 15, to: 29, overHole: 22);
        AddCapture(b, from: 22, to: 36, overHole: 29);
        AddCapture(b, from: 29, to: 42, overHole: 36);
        AddCapture(b, from: 3, to: 16, overHole: 9);
        AddCapture(b, from: 9, to: 23, overHole: 16);
        AddCapture(b, from: 16, to: 30, overHole: 23);
        AddCapture(b, from: 23, to: 37, overHole: 30);
        AddCapture(b, from: 30, to: 43, overHole: 37);
        AddCapture(b, from: 4, to: 17, overHole: 10);
        AddCapture(b, from: 10, to: 24, overHole: 17);
        AddCapture(b, from: 17, to: 31, overHole: 24);
        AddCapture(b, from: 24, to: 38, overHole: 31);
        AddCapture(b, from: 31, to: 44, overHole: 38);
        AddCapture(b, from: 11, to: 25, overHole: 18);
        AddCapture(b, from: 18, to: 32, overHole: 25);
        AddCapture(b, from: 25, to: 39, overHole: 32);
        // Horizontal captures
        AddCapture(b, from: 0, to: 2, overHole: 1);
        AddCapture(b, from: 1, to: 3, overHole: 2);
        AddCapture(b, from: 2, to: 4, overHole: 3);
        AddCapture(b, from: 5, to: 7, overHole: 6);
        AddCapture(b, from: 6, to: 8, overHole: 7);
        AddCapture(b, from: 7, to: 9, overHole: 8);
        AddCapture(b, from: 8, to: 10, overHole: 9);
        AddCapture(b, from: 9, to: 11, overHole: 10);
        AddCapture(b, from: 12, to: 14, overHole: 13);
        AddCapture(b, from: 13, to: 15, overHole: 14);
        AddCapture(b, from: 14, to: 16, overHole: 15);
        AddCapture(b, from: 15, to: 17, overHole: 16);
        AddCapture(b, from: 16, to: 18, overHole: 17);
        AddCapture(b, from: 19, to: 21, overHole: 20);
        AddCapture(b, from: 20, to: 22, overHole: 21);
        AddCapture(b, from: 21, to: 23, overHole: 22);
        AddCapture(b, from: 22, to: 24, overHole: 23);
        AddCapture(b, from: 23, to: 25, overHole: 24);
        AddCapture(b, from: 26, to: 28, overHole: 27);
        AddCapture(b, from: 27, to: 29, overHole: 28);
        AddCapture(b, from: 28, to: 30, overHole: 29);
        AddCapture(b, from: 29, to: 31, overHole: 30);
        AddCapture(b, from: 30, to: 32, overHole: 31);
        AddCapture(b, from: 33, to: 35, overHole: 34);
        AddCapture(b, from: 34, to: 36, overHole: 35);
        AddCapture(b, from: 35, to: 37, overHole: 36);
        AddCapture(b, from: 36, to: 38, overHole: 37);
        AddCapture(b, from: 37, to: 39, overHole: 38);
        AddCapture(b, from: 40, to: 42, overHole: 41);
        AddCapture(b, from: 41, to: 43, overHole: 42);
        AddCapture(b, from: 42, to: 44, overHole: 43);
     }
    static void FillOctAdj(BoardDefinition b) { 
        // Vertical octagon adjacents
        AddOctAdj(b, 4, 10);
        AddOctAdj(b, 10, 16);
        AddOctAdj(b, 16, 22);
        AddOctAdj(b, 0, 5);
        AddOctAdj(b, 5, 11);
        AddOctAdj(b, 11, 17);
        AddOctAdj(b, 17, 23);
        AddOctAdj(b, 23, 28);
        AddOctAdj(b, 1, 6);
        AddOctAdj(b, 6, 12);
        AddOctAdj(b, 12, 18);
        AddOctAdj(b, 18, 24);
        AddOctAdj(b, 24, 29);
        AddOctAdj(b, 2, 7);
        AddOctAdj(b, 7, 13);
        AddOctAdj(b, 13, 19);
        AddOctAdj(b, 19, 25);
        AddOctAdj(b, 25, 30);
        AddOctAdj(b, 3, 8);
        AddOctAdj(b, 8, 14);
        AddOctAdj(b, 14, 20);
        AddOctAdj(b, 20, 26);
        AddOctAdj(b, 26, 31);
        AddOctAdj(b, 9, 15);
        AddOctAdj(b, 15, 21);
        AddOctAdj(b, 21, 27);
        // Horizontal octagon adjacents
        AddOctAdj(b, 0, 1);
        AddOctAdj(b, 1, 2);
        AddOctAdj(b, 2, 3);
        AddOctAdj(b, 4, 5);
        AddOctAdj(b, 5, 6);
        AddOctAdj(b, 6, 7);
        AddOctAdj(b, 7, 8);
        AddOctAdj(b, 8, 9);
        AddOctAdj(b, 10, 11);
        AddOctAdj(b, 11, 12);
        AddOctAdj(b, 12, 13);
        AddOctAdj(b, 13, 14);
        AddOctAdj(b, 14, 15);
        AddOctAdj(b, 16, 17);
        AddOctAdj(b, 17, 18);
        AddOctAdj(b, 18, 19);
        AddOctAdj(b, 19, 20);
        AddOctAdj(b, 20, 21);
        AddOctAdj(b, 22, 23);
        AddOctAdj(b, 23, 24);
        AddOctAdj(b, 24, 25);
        AddOctAdj(b, 25, 26);
        AddOctAdj(b, 26, 27);
        AddOctAdj(b, 28, 29);
        AddOctAdj(b, 29, 30);
        AddOctAdj(b, 30, 31);

     }
    static void FillHomeBaseTouches(BoardDefinition b) { 
        // Home base 0 touches octagons 0,4
        b.HomeBaseTouchesOctagons[0].Add(0);
        b.HomeBaseTouchesOctagons[0].Add(4);
        // Home base 1 touches octagons 3,9
        b.HomeBaseTouchesOctagons[1].Add(3);
        b.HomeBaseTouchesOctagons[1].Add(9);
        // Home base 2 touches octagons 22,28
        b.HomeBaseTouchesOctagons[2].Add(22);
        b.HomeBaseTouchesOctagons[2].Add(28);
        // Home base 3 touches octagons 27,31
        b.HomeBaseTouchesOctagons[3].Add(27);
        b.HomeBaseTouchesOctagons[3].Add(31);
     }

     static void AddAdj(BoardDefinition b, int a, int c)
    {
        b.Adjacent[a].Add(c);
        b.Adjacent[c].Add(a);
    }

    static void AddOctAdj(BoardDefinition b, int a, int c)
    {
        b.OctAdj[a].Add(c);
        b.OctAdj[c].Add(a);
    }

    static void Diag(BoardDefinition b, int from, int to, int overOct, bool overHomeBase)
    {
        b.DiagJumps[from].Add(new BoardDefinition.DiagJump(to, overOct, overHomeBase));
        b.DiagJumps[to].Add(new BoardDefinition.DiagJump(from, overOct, overHomeBase));
    }

    static void AddCapture(BoardDefinition b, int from, int to, int overHole)
    {
        b.CaptureJumps[from].Add(new BoardDefinition.CaptureJump(to, overHole));
        b.CaptureJumps[to].Add(new BoardDefinition.CaptureJump(from, overHole));
    }

     static void AddDiag(BoardDefinition b, int a, int c, int overOct, bool overHomeBase)
    {
        Diag(b, a, c, overOct, overHomeBase);
        Diag(b, c, a, overOct, overHomeBase);
    }

}



