using System;
using System.Collections.Generic;
using System.Linq;
using GorillaChess.Engine;

namespace GorillaChess.Chess;

/// <summary>
/// Complete compact chess rules core. Squares are a1=0 through h8=63.
/// Pieces: white positive, black negative; P=1 N=2 B=3 R=4 Q=5 K=6.
/// </summary>
public sealed class ChessPosition : IChessPosition
{
    private readonly int[] _b;
    public int SideToMove { get; private set; } = 1;
    public int Castling { get; private set; } = 15; // WK WQ BK BQ
    public int EnPassant { get; private set; } = -1;
    public int Halfmove { get; private set; }
    public int Fullmove { get; private set; } = 1;
    public IReadOnlyList<int> Board => _b;

    public ChessPosition()
    {
        _b = new int[64];
        int[] back = {4,2,3,5,6,3,2,4};
        for (int f=0; f<8; f++) { _b[f]=back[f]; _b[8+f]=1; _b[48+f]=-1; _b[56+f]=-back[f]; }
    }
    private ChessPosition(ChessPosition p)
    {
        _b=(int[])p._b.Clone(); SideToMove=p.SideToMove; Castling=p.Castling;
        EnPassant=p.EnPassant; Halfmove=p.Halfmove; Fullmove=p.Fullmove;
    }
    public ChessPosition Clone() => new(this);
    public int At(int sq) => (uint)sq<64 ? _b[sq] : 0;
    public bool IsInCheck(int color) => IsAttacked(Array.IndexOf(_b, color*6), -color);
    public bool IsCheckmate => IsInCheck(SideToMove) && GetLegalMoves().Count==0;
    public bool IsStalemate => !IsInCheck(SideToMove) && GetLegalMoves().Count==0;

    public List<ChessMove> GetLegalMoves()
    {
        var result=new List<ChessMove>();
        for(int from=0;from<64;from++)
        {
            int p=_b[from]; if(Math.Sign(p)!=SideToMove) continue;
            foreach(var m in Pseudo(from,p))
            {
                var copy=Clone(); copy.ApplyUnchecked(m);
                if(!copy.IsInCheck(SideToMove)) result.Add(m);
            }
        }
        return result;
    }

    public bool TryMove(ChessMove move)
    {
        if(!GetLegalMoves().Contains(move)) return false;
        ApplyUnchecked(move); return true;
    }

    private IEnumerable<ChessMove> Pseudo(int from,int piece)
    {
        int color=Math.Sign(piece), kind=Math.Abs(piece), file=from%8, rank=from/8;
        if(kind==1)
        {
            int dr=color, nr=rank+dr;
            if((uint)nr<8 && At(nr*8+file)==0)
            {
                foreach(var m in PawnMove(from,nr*8+file,color)) yield return m;
                int start=color==1?1:6, nr2=rank+2*dr;
                if(rank==start && At(nr2*8+file)==0) yield return new ChessMove(from,nr2*8+file);
            }
            foreach(int df in new[]{-1,1})
            {
                int nf=file+df; if((uint)nf>=8 || (uint)nr>=8) continue;
                int to=nr*8+nf;
                if(Math.Sign(At(to))==-color)
                    foreach(var m in PawnMove(from,to,color)) yield return m;
                else if(to==EnPassant) yield return new ChessMove(from,to);
            }
            yield break;
        }
        if(kind==2)
        {
            int[,] d={{1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2}};
            for(int i=0;i<8;i++){int f=file+d[i,0],r=rank+d[i,1];if((uint)f<8&&(uint)r<8&&Math.Sign(At(r*8+f))!=color)yield return new ChessMove(from,r*8+f);}
            yield break;
        }
        int[][] dirs=kind==3?new[]{new[]{1,1},new[]{1,-1},new[]{-1,1},new[]{-1,-1}}:
            kind==4?new[]{new[]{1,0},new[]{-1,0},new[]{0,1},new[]{0,-1}}:
            new[]{new[]{1,1},new[]{1,-1},new[]{-1,1},new[]{-1,-1},new[]{1,0},new[]{-1,0},new[]{0,1},new[]{0,-1}};
        foreach(var d in dirs)
        {
            int f=file+d[0],r=rank+d[1];
            while((uint)f<8&&(uint)r<8)
            {
                int to=r*8+f, target=At(to);
                if(Math.Sign(target)!=color) yield return new ChessMove(from,to);
                if(target!=0) break;
                if(kind==6) break;
                f+=d[0];r+=d[1];
            }
        }
        if(kind==6 && !IsInCheck(color))
        {
            int home=color==1?4:60, kingSide=color==1?1:4, queenSide=color==1?2:8;
            int rook=color*4;
            if(from==home && (Castling&kingSide)!=0 && At(home+1)==0 && At(home+2)==0 &&
               At(home+3)==rook && !IsAttacked(home+1,-color) && !IsAttacked(home+2,-color))
                yield return new ChessMove(from,home+2);
            if(from==home && (Castling&queenSide)!=0 && At(home-1)==0 && At(home-2)==0 && At(home-3)==0 &&
               At(home-4)==rook && !IsAttacked(home-1,-color) && !IsAttacked(home-2,-color))
                yield return new ChessMove(from,home-2);
        }
    }

    private IEnumerable<ChessMove> PawnMove(int from,int to,int color)
    {
        int rank=to/8;
        if(rank==0||rank==7)
            foreach(int promotion in new[]{5,4,3,2}) yield return new ChessMove(from,to,promotion);
        else yield return new ChessMove(from,to);
    }

    private bool IsAttacked(int sq,int by)
    {
        if(sq<0) return false;
        int f=sq%8,r=sq/8;
        // Pawn source rank is one step behind the target relative to attacking color.
        int pawnRank=r-by;
        foreach(int df in new[]{-1,1}) {int pf=f+df;if((uint)pf<8&&(uint)pawnRank<8&&At(pawnRank*8+pf)==by) return true;}
        int[,] n={{1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2}};
        for(int i=0;i<8;i++){int nf=f+n[i,0],nr=r+n[i,1];if((uint)nf<8&&(uint)nr<8&&At(nr*8+nf)==by*2)return true;}
        for(int df=-1;df<=1;df++)for(int dr=-1;dr<=1;dr++)
        {
            if(df==0&&dr==0)continue;
            int nf=f+df,nr=r+dr,dist=1;
            while((uint)nf<8&&(uint)nr<8)
            {
                int p=At(nr*8+nf);
                if(p!=0)
                {
                    if(Math.Sign(p)==by)
                    {
                        int k=Math.Abs(p);
                        if(k==6&&dist==1 || (df==0||dr==0)&& (k==4||k==5) ||
                           (df!=0&&dr!=0)&&(k==3||k==5)) return true;
                    }
                    break;
                }
                nf+=df;nr+=dr;dist++;
            }
        }
        return false;
    }

    private void ApplyUnchecked(ChessMove m)
    {
        int piece=_b[m.From], captured=_b[m.To], color=Math.Sign(piece), kind=Math.Abs(piece);
        _b[m.From]=0;
        if(kind==1 && m.To==EnPassant && captured==0) { int cap=m.To-color*8; captured=_b[cap]; _b[cap]=0; }
        _b[m.To]=m.Promotion==0?piece:color*m.Promotion;
        if(kind==6 && Math.Abs(m.To-m.From)==2)
        {
            int rookFrom=m.To>m.From?m.From+3:m.From-4, rookTo=m.To>m.From?m.From+1:m.From-1;
            _b[rookTo]=_b[rookFrom];_b[rookFrom]=0;
        }
        if(kind==6) Castling &= color==1?~3:~12;
        if(kind==4) ClearRookRight(m.From);
        if(Math.Abs(captured)==4) ClearRookRight(m.To);
        EnPassant=kind==1&&Math.Abs(m.To-m.From)==16?(m.From+m.To)/2:-1;
        Halfmove=kind==1||captured!=0?0:Halfmove+1;
        if(color==-1) Fullmove++;
        SideToMove=-color;
    }
    private void ClearRookRight(int square)
    {
        if(square==0)Castling&=~2; if(square==7)Castling&=~1;
        if(square==56)Castling&=~8; if(square==63)Castling&=~4;
    }


    // IChessPosition adapter consumed by the built-in search engine.
    IChessPosition IChessPosition.Clone() => Clone();
    IReadOnlyList<ChessMove> IChessPosition.GetLegalMoves() => GetLegalMoves();
    void IChessPosition.MakeMove(ChessMove move)
    {
        if (!TryMove(move)) throw new InvalidOperationException("The engine attempted an illegal move.");
    }
    bool IChessPosition.IsCheckmate() => IsCheckmate;
    bool IChessPosition.IsDraw() => IsStalemate || Halfmove >= 100 || IsInsufficientMaterial();
    bool IChessPosition.IsInCheck() => IsInCheck(SideToMove);
    int IChessPosition.GetPieceAt(int square) => At(square);

    private bool IsInsufficientMaterial()
    {
        int bishops = 0, knights = 0, other = 0, bishopColor = -1;
        for (int square = 0; square < 64; square++)
        {
            int piece = Math.Abs(_b[square]);
            if (piece == 0 || piece == 6) continue;
            if (piece == 2) knights++;
            else if (piece == 3)
            {
                bishops++;
                int color = ((square % 8) + (square / 8)) & 1;
                if (bishopColor == -1) bishopColor = color;
                else if (bishopColor != color) other++;
            }
            else other++;
        }
        if (other != 0) return false;
        if (bishops == 0 && knights <= 1) return true;
        if (knights == 0 && other == 0 && bishops > 0)
        {
            int color = -1;
            for (int square = 0; square < 64; square++)
                if (Math.Abs(_b[square]) == 3)
                {
                    int current = ((square % 8) + (square / 8)) & 1;
                    if (color == -1) color = current;
                    else if (color != current) return false;
                }
            return true;
        }
        return false;
    }

    public static ChessPosition FromFen(string fen)
    {
        var parts=fen.Split(' ');
        if(parts.Length<4) throw new ArgumentException("Invalid FEN.");
        var p=new ChessPosition(); Array.Clear(p._b,0,64);
        var rows=parts[0].Split('/');
        if(rows.Length!=8) throw new ArgumentException("Invalid FEN board.");
        for(int row=0;row<8;row++)
        {
            int file=0, rank=7-row;
            foreach(char c in rows[row])
            {
                if(char.IsDigit(c)){file+=c-'0';continue;}
                int code=char.ToUpperInvariant(c) switch {'P'=>1,'N'=>2,'B'=>3,'R'=>4,'Q'=>5,'K'=>6,_=>0};
                if(code==0||file>7)throw new ArgumentException("Invalid FEN piece.");
                p._b[rank*8+file++]=char.IsUpper(c)?code:-code;
            }
            if(file!=8)throw new ArgumentException("Invalid FEN rank.");
        }
        p.SideToMove=parts[1]=="w"?1:-1;
        p.Castling=0;
        if(parts[2].Contains("K"))p.Castling|=1;if(parts[2].Contains("Q"))p.Castling|=2;
        if(parts[2].Contains("k"))p.Castling|=4;if(parts[2].Contains("q"))p.Castling|=8;
        p.EnPassant=parts[3]=="-"?-1:(parts[3][1]-'1')*8+parts[3][0]-'a';
        if(parts.Length>4 && int.TryParse(parts[4],out int half)) p.Halfmove=half;
        if(parts.Length>5 && int.TryParse(parts[5],out int full)) p.Fullmove=full;
        return p;
    }

    public string ToFen()
    {
        var rows=new List<string>();
        for(int r=7;r>=0;r--){int empty=0;string row="";for(int f=0;f<8;f++){int p=At(r*8+f);if(p==0){empty++;continue;}if(empty>0){row+=empty;empty=0;}char c=" PNBRQK"[Math.Abs(p)];row+=p>0?c:char.ToLowerInvariant(c);}if(empty>0)row+=empty;rows.Add(row);}
        string rights=(Castling&1)!=0?"K":"";rights+=(Castling&2)!=0?"Q":"";rights+=(Castling&4)!=0?"k":"";rights+=(Castling&8)!=0?"q":"";
        return string.Join("/",rows)+" "+(SideToMove==1?"w":"b")+" "+(rights==""?"-":rights)+" "+(EnPassant<0?"-":Square(EnPassant))+" "+Halfmove+" "+Fullmove;
    }
    public static string Square(int i)=>$"{(char)('a'+i%8)}{(char)('1'+i/8)}";
}
