type Props = { noodleId: string; toppingIds: string[] };

const toppingAssets: Record<string, { x: number; y: number; width: number; height: number }> = {
  tai: { x: 470, y: 525, width: 118, height: 68 },
  nam: { x: 773, y: 522, width: 120, height: 69 },
  gan: { x: 458, y: 585, width: 92, height: 63 },
  'cha-bo': { x: 835, y: 580, width: 82, height: 66 },
  'cha-cua': { x: 520, y: 642, width: 91, height: 59 },
  'gio-nac': { x: 635, y: 653, width: 92, height: 54 },
  'gio-gan': { x: 750, y: 640, width: 98, height: 63 }
};

export default function BowlPreview({ noodleId, toppingIds }: Props) {
  const noodleAsset = noodleId === 'bun-to' ? 'bun-to' : noodleId === 'bun-nho' ? 'bun-nho' : 'mi';

  return <section className="bowl-preview" aria-label="Bowl preview">
    <img src={`${import.meta.env.BASE_URL}bowl-broth-base.jpg`} alt="A bowl of bun bo broth" />
    <svg viewBox="0 0 1376 768" role="img" aria-label="Your selected noodles and toppings in the bowl" preserveAspectRatio="none">
      <defs>
        <clipPath id="broth-area"><path d="M426 570 C430 501 528 453 686 450 C843 453 947 504 952 570 C956 650 860 734 688 775 C519 739 418 651 426 570Z" /></clipPath>
      </defs>
      <g clipPath="url(#broth-area)">
        <image href={`${import.meta.env.BASE_URL}noodles/${noodleAsset}.png`} x="448" y="430" width="492" height="355" preserveAspectRatio="none" />
        {toppingIds.map(id => {
          const item = toppingAssets[id];
          if (!item) return null;
          return <image key={id} href={`${import.meta.env.BASE_URL}toppings/${id}.png`} x={item.x} y={item.y} width={item.width} height={item.height} preserveAspectRatio="xMidYMid meet" />;
        })}
      </g>
    </svg>
  </section>;
}

