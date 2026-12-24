using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public sealed class A16Address : Address
    {
        private const int Dimensions = 8;

        public A16Address() : base("a16")
        {
        }

        public override BoardState GetInitialState(Entity player1, Entity player2)
        {
            Tile[,] tiles = new Tile[Dimensions, Dimensions];
            Random rnd = new Random();

            for (int x = 0; x < Dimensions; x++)
            {
                for (int y = 0; y < Dimensions; y++)
                {
                    TileAttributes attributes = TileAttributes.GravDown;

                    if (y >= (int)(Dimensions / 2))
                    {
                        if (y >= Dimensions / 2)
                        {
                            attributes &= ~TileAttributes.GravDown;
                            attributes |= TileAttributes.GravUp;
                        }
                    }

                    tiles[x, y] = new Tile(new Point(x, y), attributes);
                }
            }

            return new BoardState(tiles, player1, player2);
        }
    }
}
