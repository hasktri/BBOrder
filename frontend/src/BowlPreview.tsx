type Props = { noodleId: string; toppingIds: string[]; reactionKey: number; totalPrice: number };

const toppingAssets: Record<string, { x: number; y: number; width: number; height: number }> = {
  tai: { x: 476, y: 496, width: 118, height: 68 },
  nam: { x: 775, y: 495, width: 120, height: 69 },
  gan: { x: 459, y: 594, width: 92, height: 63 },
  'cha-bo': { x: 826, y: 592, width: 82, height: 66 },
  'cha-cua': { x: 475, y: 651, width: 91, height: 59 },
  'gio-nac': { x: 640, y: 705, width: 92, height: 54 },
  'gio-gan': { x: 783, y: 651, width: 98, height: 63 }
};

export default function BowlPreview({ noodleId, toppingIds, reactionKey, totalPrice }: Props) {
  const noodleAsset = noodleId === 'bun-to' ? 'bun-to' : noodleId === 'bun-nho' ? 'bun-nho' : 'mi';
  const outfitAsset = totalPrice <= 30000
    ? 'outfits/long-sleeve.jpg'
    : totalPrice <= 35000
      ? 'outfits/short-sleeve.jpg'
      : totalPrice <= 40000
        ? 'outfits/tank-top.jpg'
        : totalPrice <= 45000
          ? 'bowl-broth-base.jpg'
          : `outfits/${Math.min(75, Math.max(50, Math.floor(totalPrice / 5000) * 5))}.jpg`;

  return <section className="bowl-preview" aria-label="Bowl preview">
    <img src={`${import.meta.env.BASE_URL}${outfitAsset}`} alt="A bowl of bun bo broth" />
    <svg viewBox="0 0 1376 768" role="img" aria-label="Your selected noodles and toppings in the bowl" preserveAspectRatio="none">
      <defs>
        <clipPath id="broth-area"><path d="M426 570 C430 501 528 453 686 450 C843 453 947 504 952 570 C956 650 860 734 688 775 C519 739 418 651 426 570Z" /></clipPath>
      </defs>
      <g clipPath="url(#broth-area)">
        <image href={`${import.meta.env.BASE_URL}noodles/${noodleAsset}.png`} x="464" y="442" width="460" height="331" preserveAspectRatio="none" />
        {toppingIds.map(id => {
          const item = toppingAssets[id];
          if (!item) return null;
          // Keep the requested large art for a few toppings, then shrink it slightly
          // as the bowl fills so every selected ingredient stays distinct.
          const scale = 2.5;
          const width = item.width * scale;
          const height = item.height * scale;
          return <image key={id} href={`${import.meta.env.BASE_URL}toppings/${id}.png`} x={item.x - (width-item.width)/2} y={item.y - (height-item.height)/2} width={width} height={height} preserveAspectRatio="xMidYMid meet" />;
        })}
        {reactionKey > 0 && <g key={reactionKey} className="bowl-ripple">
          <ellipse className="ripple-one" cx="686" cy="590" rx="42" ry="19" />
          <ellipse className="ripple-two" cx="686" cy="590" rx="42" ry="19" />
        </g>}
      </g>
      <image key={`steam-main-${reactionKey}`} className="steam-cloud steam-cloud-main" href={`${import.meta.env.BASE_URL}effects/steam.png`} x="477" y="405" width="422" height="254" preserveAspectRatio="none" />
      <image key={`steam-soft-${reactionKey}`} className="steam-cloud steam-cloud-soft" href={`${import.meta.env.BASE_URL}effects/steam.png`} x="557" y="423" width="260" height="157" preserveAspectRatio="none" />
    </svg>
  </section>;
}








