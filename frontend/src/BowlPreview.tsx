type Props = { noodleId: string; toppingIds: string[] };

const toppingAssets: Record<string, { x: number; y: number; width: number; height: number }> = {
  tai: { x: 466, y: 466, width: 148, height: 86 },
  nam: { x: 758, y: 463, width: 152, height: 88 },
  gan: { x: 457, y: 531, width: 118, height: 80 },
  'cha-bo': { x: 817, y: 523, width: 105, height: 84 },
  'cha-cua': { x: 512, y: 573, width: 116, height: 75 },
  'gio-nac': { x: 617, y: 587, width: 117, height: 68 },
  'gio-gan': { x: 735, y: 570, width: 125, height: 80 }
};

export default function BowlPreview({ noodleId, toppingIds }: Props) {
  const noodleAsset = noodleId === 'bun-to' ? 'bun-to' : noodleId === 'bun-nho' ? 'bun-nho' : 'mi';

  return <section className="bowl-preview" aria-label="Bowl preview">
    <img src={`${import.meta.env.BASE_URL}bowl-broth-base.jpg`} alt="A bowl of bun bo broth" />
    <svg viewBox="0 0 1365 640" role="img" aria-label="Your selected noodles and toppings in the bowl" preserveAspectRatio="none">
      <defs>
        <clipPath id="broth-area"><path d="M452 535 C452 478 533 442 682 440 C830 440 922 477 930 534 C937 590 832 627 683 640 C537 627 446 590 452 535Z" /></clipPath>
      </defs>
      <g clipPath="url(#broth-area)">
        <image href={`${import.meta.env.BASE_URL}noodles/${noodleAsset}.png`} x="450" y="433" width="483" height="218" preserveAspectRatio="none" />
        {toppingIds.map(id => {
          const item = toppingAssets[id];
          if (!item) return null;
          return <image key={id} href={`${import.meta.env.BASE_URL}toppings/${id}.png`} x={item.x} y={item.y} width={item.width} height={item.height} preserveAspectRatio="xMidYMid meet" />;
        })}
      </g>
    </svg>
  </section>;
}
