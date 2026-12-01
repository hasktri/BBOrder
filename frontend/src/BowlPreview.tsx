type Props = { noodleId: string; toppingIds: string[]; reactionKey: number };

const toppingAssets: Record<string, { x: number; y: number; width: number; height: number }> = {
  tai: { x: 470, y: 525, width: 118, height: 68 },
  nam: { x: 773, y: 522, width: 120, height: 69 },
  gan: { x: 458, y: 585, width: 92, height: 63 },
  'cha-bo': { x: 835, y: 580, width: 82, height: 66 },
  'cha-cua': { x: 520, y: 642, width: 91, height: 59 },
  'gio-nac': { x: 635, y: 653, width: 92, height: 54 },
  'gio-gan': { x: 750, y: 640, width: 98, height: 63 }
};

export default function BowlPreview({ noodleId, toppingIds, reactionKey }: Props) {
  const noodleAsset = noodleId === 'bun-to' ? 'bun-to' : noodleId === 'bun-nho' ? 'bun-nho' : 'mi';

  return <section className="bowl-preview" aria-label="Bowl preview">
    <img src={`${import.meta.env.BASE_URL}bowl-broth-base.jpg`} alt="A bowl of bun bo broth" />
    <svg viewBox="0 0 1376 768" role="img" aria-label="Your selected noodles and toppings in the bowl" preserveAspectRatio="none">
      <defs>
        <clipPath id="broth-area"><path d="M426 570 C430 501 528 453 686 450 C843 453 947 504 952 570 C956 650 860 734 688 775 C519 739 418 651 426 570Z" /></clipPath>
        <clipPath id="chest-area"><path d="M492 183 C548 165 611 203 686 208 C761 203 824 165 880 183 L908 343 C849 372 773 392 687 399 C600 392 521 372 464 343Z" /></clipPath>
      </defs>
      <g clipPath="url(#broth-area)">
        <image href={`${import.meta.env.BASE_URL}noodles/${noodleAsset}.png`} x="448" y="430" width="492" height="355" preserveAspectRatio="none" />
        {toppingIds.map(id => {
          const item = toppingAssets[id];
          if (!item) return null;
          const scale = 2.5;
          const width = item.width * scale;
          const height = item.height * scale;
          return <image key={id} href={`${import.meta.env.BASE_URL}toppings/${id}.png`} x={item.x - (width-item.width)/2} y={item.y - (height-item.height)/2} width={width} height={height} preserveAspectRatio="xMidYMid meet" />;
        })}
      </g>
      <image className="steam-cloud steam-cloud-main" href={`${import.meta.env.BASE_URL}effects/steam.png`} x="477" y="315" width="422" height="254" preserveAspectRatio="none" />
      <image className="steam-cloud steam-cloud-soft" href={`${import.meta.env.BASE_URL}effects/steam.png`} x="557" y="356" width="260" height="157" preserveAspectRatio="none" />
      <g key={reactionKey} className={reactionKey > 0 ? "chest-bounce" : "chest-idle"} clipPath="url(#chest-area)">
        <image href={`${import.meta.env.BASE_URL}bowl-broth-base.jpg`} x="0" y="0" width="1376" height="768" preserveAspectRatio="none" />
      </g>
    </svg>
  </section>;
}


