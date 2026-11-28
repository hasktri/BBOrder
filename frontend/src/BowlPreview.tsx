type Props = { noodleId: string; toppingIds: string[] };

const toppingAssets: Record<string, { x: number; y: number; width: number; height: number }> = {
  tai: { x: 474, y: 466, width: 130, height: 76 },
  nam: { x: 770, y: 463, width: 134, height: 78 },
  gan: { x: 462, y: 529, width: 103, height: 70 },
  'cha-bo': { x: 824, y: 523, width: 91, height: 72 },
  'cha-cua': { x: 518, y: 576, width: 101, height: 65 },
  'gio-nac': { x: 617, y: 588, width: 102, height: 59 },
  'gio-gan': { x: 729, y: 574, width: 109, height: 70 }
};

export default function BowlPreview({ noodleId, toppingIds }: Props) {
  const isSmallBun = noodleId === 'bun-nho';
  const isMi = noodleId.startsWith('mi-');
  const noodleCount = isSmallBun ? 25 : isMi ? 21 : 17;
  const noodleColor = isMi ? '#f4d17c' : isSmallBun ? '#f1d9a6' : '#f4dfb4';
  const shadowWidth = isSmallBun ? 6 : isMi ? 7 : 9;
  const strandWidth = isSmallBun ? 4 : isMi ? 4.5 : 6;

  const horizontal = Array.from({ length: noodleCount }, (_, i) => {
    const y = 447 + i * (184 / Math.max(1, noodleCount - 1));
    const offset = (i % 2) * 8;
    return `M425 ${y + 16} C474 ${y - 15 + offset}, 516 ${y + 23 - offset}, 565 ${y - 1} S651 ${y + 15}, 696 ${y - 4 + offset} S784 ${y - 19}, 830 ${y + 7} S914 ${y + 20 - offset}, 960 ${y - 5}`;
  });
  const crosswise = Array.from({ length: 15 }, (_, i) => {
    const x = 468 + i * 31;
    const offset = (i % 2) * 10;
    return `M${x} 422 C${x - 30 + offset} 468, ${x + 28} 493, ${x - 7} 530 S${x + 30} 593, ${x - 4} 655`;
  });
  const noodlePaths = [...horizontal, ...crosswise];

  return <section className="bowl-preview" aria-label="Bowl preview">
    <img src={`${import.meta.env.BASE_URL}bowl-broth-base.jpg`} alt="A bowl of bun bo broth" />
    <svg viewBox="0 0 1365 640" role="img" aria-label="Your selected noodles and toppings in the bowl" preserveAspectRatio="none">
      <defs>
        <clipPath id="broth-area"><path d="M452 535 C452 478 533 442 682 440 C830 440 922 477 930 534 C937 590 832 627 683 640 C537 627 446 590 452 535Z" /></clipPath>
      </defs>
      <g clipPath="url(#broth-area)">
        {noodlePaths.map((d, i) => <g key={`noodle-${i}`}>
          <path d={d} fill="none" stroke="#743d25" strokeWidth={shadowWidth} strokeLinecap="round" opacity=".7" />
          <path d={d} fill="none" stroke={noodleColor} strokeWidth={strandWidth} strokeLinecap="round" />
          <path d={d} fill="none" stroke="#fff1d0" strokeWidth={Math.max(1.5, strandWidth * .28)} strokeLinecap="round" opacity=".8" />
        </g>)}
        {toppingIds.map(id => {
          const item = toppingAssets[id];
          if (!item) return null;
          return <image key={id} href={`${import.meta.env.BASE_URL}toppings/${id}.png`} x={item.x} y={item.y} width={item.width} height={item.height} preserveAspectRatio="xMidYMid meet" />;
        })}
        <g transform="translate(682 533)">
          <path d="M-52 5 Q-28 -10 -7 2 T42 -2 M-36 19 Q-12 5 12 15 T48 11 M-42 -9 Q-20 -25 5 -12 T40 -17" fill="none" stroke="#527139" strokeWidth="3" strokeLinecap="round" />
          <path d="M-34 0 C-49 -23 -38 -37 -20 -22 Q-16 -12 -34 0 M-13 -7 C-29 -34 -14 -45 -2 -28 Q1 -18 -13 -7 M8 -8 C5 -35 24 -40 29 -22 Q28 -11 8 -8 M29 0 C34 -25 53 -24 53 -8 Q49 2 29 0 M-22 19 C-35 0 -21 -12 -9 1 Q-8 10 -22 19 M4 15 C-2 -8 16 -18 23 -2 Q22 8 4 15 M28 17 C32 0 49 0 48 12 Q43 20 28 17" fill="#577d3c" stroke="#3e5e31" strokeWidth="2" />
          <path d="M-7 3 C-17 -18 -1 -28 8 -12 Q8 -3 -7 3 M19 -1 C17 -22 34 -28 39 -13 Q37 -5 19 -1" fill="#78994d" stroke="#4c6a37" strokeWidth="2" />
          {Array.from({ length: 13 }, (_, i) => <circle key={i} cx={-43 + ((i * 29) % 84)} cy={-14 + ((i * 17) % 39)} r={i % 3 === 0 ? 3.2 : 2.4} fill={i % 2 === 0 ? '#78a14a' : '#a3ba64'} stroke="#56753a" strokeWidth=".7" />)}
        </g>
      </g>
    </svg>
  </section>;
}
