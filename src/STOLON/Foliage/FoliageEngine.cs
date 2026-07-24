using MonoGame.Extended;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public sealed class FoliageEngine : IUpdatable
    {
        private readonly ITexture2DCollection _textures;
        private readonly Random _random;

        private readonly List<WeakReference<Foliage>> _foliages; // its a word.
        private readonly FoliageTexture[] _foliageTextures;

        private const int MaxFoliages = 100;

        public FoliageEngine(ITexture2DCollection textures, Random random)
        {
            _textures = textures;
            _random = random;

            _foliages = new List<WeakReference<Foliage>>(MaxFoliages);

            List<Texture2D> foliageTextures = new List<Texture2D>();

            foliageTextures.AddRange(textures.Resources.Where(kvp => kvp.Key.Contains("foliage")).Select(kvp => kvp.Value));

            _foliageTextures = foliageTextures.Select(t => new FoliageTexture(t)).OrderBy(t => t.Texture.Name).ToArray();
        }

        internal int Register(Foliage foliage)
        {
            _foliages.Add(new WeakReference<Foliage>(foliage));

            int seed = _random.Next();

            unchecked
            {
                seed *= foliage.GetHashCode();
                seed = Math.Abs(seed);
            }

            return seed;
        }

        internal void Deregister(Foliage foliage)
        {
            _foliages.RemoveAll(wr => wr.TryGetTarget(out Foliage? f) && f == foliage);
        }

        internal FoliageTexture? GetFoliageTexture(int seed, int index, int sizeX, int sizeY, CornerType? cornerType, bool mirrored, out Vector2 offset)
        {
            int foliageTextureIndex;
            FoliageTexture[] availableFoliageTextures = _foliageTextures
                .Where(f => f.CornerType == cornerType &&
                            f.BaseLength < sizeX &&
                            f.Texture.Bounds.Height - f.BaseY < sizeY)
                .ToArray();

            if (availableFoliageTextures.Length == 0)
            {
                //Console.WriteLine("failed for (" + sizeX + ", " + sizeY + ")");
                offset = default;
                return null;
            }

            unchecked
            {
                int hash = seed;
                hash = hash * 397 ^ index;
                //hash = hash * 397 ^ (sizeX << 16) | (sizeY & 0xFFFF); // might wanna remove this later. (causes alot of texture switches when changing point to point distances)
                hash = hash * 397 ^ (mirrored ? 1 : 0);
                hash = Math.Abs(hash);
                foliageTextureIndex = hash % availableFoliageTextures.Length;
            }

            FoliageTexture result = availableFoliageTextures[foliageTextureIndex];
            float baseYOffset = -result.Texture.Height + result.BaseY;

            if (result.IsCorner)
            {
                offset = mirrored
                    ? new Vector2(result.BaseX - result.Texture.Width, baseYOffset)
                    : new Vector2(-result.BaseX, baseYOffset);
            }
            else
            {
                float baseXOffset = mirrored
                    ? -(result.Texture.Width - (result.BaseLength + result.BaseX)) - (result.BaseLength / 2) // its never easy...
                    : -result.BaseX - (result.BaseLength / 2);

                offset = new Vector2(baseXOffset, baseYOffset);
            }

            //Console.WriteLine(result.Texture.Name + " for (" + sizeX + ", " + sizeY + ")" + (mirrored ? " [mirrored]" : string.Empty));

            return result;
        }

        public void Update(int elapsedMilliseconds) // doesnt do anything yet as i dont have a wind shader..... (also doesnt get called!!)
        {

        }
    }
}
