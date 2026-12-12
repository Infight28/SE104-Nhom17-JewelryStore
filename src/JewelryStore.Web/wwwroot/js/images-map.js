// Tải ảnh đã tách khỏi Base64. Giữ nguyên các khóa mà prototype dùng.
(function () {
  'use strict';
  const filenames = ["bracelet-box.jpg", "bracelet-gold.jpg", "earring-gold.jpg", "earring-pearl.jpg", "gem-sapphire.jpg", "gold-bar.jpg", "gold-bullion-set.jpg", "gold-display.jpg", "hero-showcase.jpg", "jewelry-luxury.jpg", "necklace-gold.jpg", "ring-diamond.jpg", "ring-gold.jpg", "ring-plain-gold.jpg", "ring-ruby.jpg", "ring-solitaire.jpg", "silver-set.jpg"];
  const root = new URL('../images/', document.currentScript.src);
  window.IMAGES = Object.fromEntries(filenames.map(name => [name, new URL(name, root).href]));
})();
