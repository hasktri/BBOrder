import React from 'react';

type Props = { noodleId: string; toppingIds: string[] };

const noodleColors: Record<string, string> = {
  'bun-to': '#f2d89c', 'bun-nho': '#f4dfa9', 'mi-1': '#f1c66f',
  'mi-15': '#f1c66f', 'mi-2': '#f1c66f'
};

export default function BowlPreview({ noodleId, toppingIds }: Props) {
  const noodles = noodleId === 'bun-nho' ? 12 : noodleId.startsWith('mi-') ? (noodleId === 'mi-2' ? 14 : noodleId === 'mi-15' ? 10 : 7) : 6;
  const noodleColor = noodleColors[noodleId] || '#f2d89c';
  const positions: Record<string, [number, number]> = {
    tai: [555, 535], nam: [650, 520], gan: [735, 548],
    'cha-bo': [815, 536], 'cha-cua': [590, 578], 'gio-nac': [690, 577], 'gio-gan': [778, 582]
  };
  const meatColor: Record<string, string> = { tai: '#8f4937', nam: '#744235', gan: '#b87637', 'cha-bo': '#8a4439', 'cha-cua': '#dfb57b', 'gio-nac': '#f0d4a1', 'gio-gan': '#d7ae78' };

  return <section className="bowl-preview" aria-label="Bowl preview">
    <img src={`${import.meta.env.BASE_URL}bowl-broth-base.jpg`} alt="A bowl of bun bo broth" />
    <svg viewBox="0 0 1365 640" role="img" aria-label="Your selected noodles and toppings in the bowl" preserveAspectRatio="none">
      <defs><clipPath id="broth-area"><path d="M444 529 C458 481 540 462 678 462 C812 462 911 484 934 529 C956 574 887 626 681 640 C518 637 426 587 444 529Z"/></clipPath></defs>
      <g clipPath="url(#broth-area)">
        {Array.from({ length: noodles }, (_, i) => {
          const x = 505 + (i % 5) * 76 + Math.floor(i / 5) * 12;
          const y = 552 + Math.floor(i / 5) * 21 + (i % 2) * 6;
          return <path key={`noodle-${i}`} d={`M${x} ${y} C${x+24} ${y-24},${x+45} ${y+25},${x+68} ${y-2} S${x+108} ${y+16},${x+128} ${y-10}`} fill="none" stroke="#592a1c" strokeWidth={noodleId.startsWith('mi-') ? 8 : 11} strokeLinecap="round" opacity=".52" />;
        })}
        {Array.from({ length: noodles }, (_, i) => {
          const x = 505 + (i % 5) * 76 + Math.floor(i / 5) * 12;
          const y = 548 + Math.floor(i / 5) * 21 + (i % 2) * 6;
          return <path key={`noodle-light-${i}`} d={`M${x} ${y} C${x+24} ${y-24},${x+45} ${y+25},${x+68} ${y-2} S${x+108} ${y+16},${x+128} ${y-10}`} fill="none" stroke={noodleColor} strokeWidth={noodleId.startsWith('mi-') ? 5 : 7} strokeLinecap="round" />;
        })}
        {toppingIds.map((id) => {
          const [x, y] = positions[id] || [680, 550];
          const fill = meatColor[id] || '#9b513b';
          if (id === 'tai' || id === 'nam') return <g key={id} transform={`translate(${x} ${y}) rotate(-12)`}><ellipse rx="47" ry="19" fill="#4f251e" opacity=".35"/><ellipse cy="-3" rx="45" ry="17" fill={fill}/><path d="M-37 -5 Q-8 -22 17 -4 T38 -5" fill="none" stroke="#d68d68" strokeWidth="3" opacity=".7"/><path d="M-25 6 Q0 -6 29 5" fill="none" stroke="#e5ad8b" strokeWidth="2" opacity=".65"/></g>;
          if (id === 'gan') return <g key={id} transform={`translate(${x} ${y}) rotate(18)`}><path d="M-28 -10 Q-30 -22 -17 -22 H18 Q30 -20 26 -8 L20 10 Q17 19 4 18 H-19 Q-31 15 -28 -10Z" fill={fill} stroke="#784321" strokeWidth="3"/><path d="M-20 -7 Q0 -14 20 -5 M-18 5 Q0 -2 18 5" fill="none" stroke="#e0a35e" strokeWidth="3"/></g>;
          const size = id.startsWith('gio-') ? 22 : 19;
          return <g key={id} transform={`translate(${x} ${y}) rotate(${id==='cha-cua'?12:-8})`}><ellipse rx={size+2} ry={size} fill="#48251d" opacity=".35"/><ellipse cy="-3" rx={size} ry={size-2} fill={fill} stroke="#8a5839" strokeWidth="3"/><ellipse cy="-5" rx={size-7} ry={size-9} fill={id==='cha-bo'?'#a85943':id==='cha-cua'?'#f1d19b':'#f3dfb7'}/>{id.startsWith('gio-')&&<><circle cx="-5" cy="-8" r="2" fill="#a98b65"/><circle cx="6" cy="-3" r="2" fill="#a98b65"/><circle cx="0" cy="5" r="2" fill="#a98b65"/></>}</g>;
        })}
      </g>
    </svg>
  </section>;
}

