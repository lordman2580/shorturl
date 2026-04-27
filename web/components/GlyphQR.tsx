"use client";

import { useMemo } from "react";

type Props = {
  seed: string;
  size?: number;
  dark?: string;
  light?: string;
};

export default function GlyphQR({
  seed,
  size = 132,
  dark = "#0a0a0a",
  light = "transparent",
}: Props) {
  const cells = 21;

  const grid = useMemo<number[][]>(() => {
    let h = 2166136261;
    for (let i = 0; i < seed.length; i++) {
      h ^= seed.charCodeAt(i);
      h = Math.imul(h, 16777619);
    }
    const rand = (): number => {
      h ^= h << 13;
      h ^= h >>> 17;
      h ^= h << 5;
      return ((h >>> 0) % 1000) / 1000;
    };
    const g: number[][] = Array.from({ length: cells }, () =>
      Array.from({ length: cells }, () => (rand() > 0.52 ? 1 : 0))
    );
    for (let y = 0; y < cells; y++) {
      for (let x = 0; x < cells / 2; x++) {
        g[y][cells - 1 - x] = g[y][x];
      }
    }
    const stamp = (ox: number, oy: number) => {
      for (let y = 0; y < 7; y++) {
        for (let x = 0; x < 7; x++) {
          const edge = x === 0 || x === 6 || y === 0 || y === 6;
          const inner = x >= 2 && x <= 4 && y >= 2 && y <= 4;
          g[oy + y][ox + x] = edge || inner ? 1 : 0;
        }
      }
    };
    stamp(0, 0);
    stamp(cells - 7, 0);
    stamp(0, cells - 7);
    for (let i = 0; i < 8; i++) {
      if (g[7]) g[7][i] = 0;
      if (g[i]) g[i][7] = 0;
      if (g[7]) g[7][cells - 1 - i] = 0;
      if (g[i]) g[i][cells - 8] = 0;
      if (g[cells - 8]) g[cells - 8][i] = 0;
      if (g[cells - 1 - i]) g[cells - 1 - i][7] = 0;
    }
    return g;
  }, [seed]);

  const cell = size / cells;

  return (
    <svg
      width={size}
      height={size}
      viewBox={`0 0 ${size} ${size}`}
      aria-label="QR preview"
    >
      <rect width={size} height={size} fill={light} />
      {grid.map((row, y) =>
        row.map((v, x) =>
          v ? (
            <rect
              key={`${x}-${y}`}
              x={x * cell}
              y={y * cell}
              width={cell + 0.4}
              height={cell + 0.4}
              fill={dark}
            />
          ) : null
        )
      )}
    </svg>
  );
}
