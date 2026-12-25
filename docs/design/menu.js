// Read-only design study. Prices are the default per-person amounts in the demo,
// including drinks. The real app uses PackagePricing for all calculations.
const menus = [
  { id:'brunch', brand:'Pearl Feast Studio', district:'Kızılcahamam', min:15, price:1159, drinks:379, stars:92, votes:19,
    title:['Hafta Sonu Brunch’ı','Weekend Brunch'], dish:['Briyoş ekmeğiyle Fransız tostu','Brioche French toast'], type:'cup' },
  { id:'seafood', brand:'Bosphorus Table', district:'Çankaya', min:25, price:2120, drinks:470, stars:54, votes:11,
    title:['Deniz Ürünleri Daveti','Seafood Reception'], dish:['Karadeniz somon fileto','Black Sea salmon fillet'], type:'cloche' },
  { id:'garden', brand:'Opal Garden Catering', district:'Kahramankazan', min:15, price:1319, drinks:419, stars:88, votes:18,
    title:['Vejetaryen Bahçe Menüsü','Vegetarian Garden Menu'], dish:['Yabani mantarlı arpa risotto','Wild mushroom barley risotto'], type:'leaf' },
  { id:'wedding', brand:'Maison Elise Catering', district:'Sincan', min:25, price:1949, drinks:499, stars:77, votes:16,
    title:['Düğün Yemeği','Wedding Dinner'], dish:['Tarhunlu kremalı tavuk','Tarragon cream chicken'], type:'glass' },
  { id:'table', brand:'Azure Plate Company', district:'Altındağ', min:20, price:1480, drinks:430, stars:49, votes:10,
    title:['Akdeniz Sofrası','Mediterranean Table'], dish:['Limonlu ve kekikli tavuk şiş','Lemon oregano chicken souvlaki'], type:'cloche' },
  { id:'family', brand:'Golden Apron Events', district:'Keçiören', min:20, price:1349, drinks:399, stars:63, votes:13,
    title:['Aile Kutlaması','Family Celebration'], dish:['Kayısı soslu fırın hindi','Apricot glazed roast turkey'], type:'glass' },
  { id:'gala', brand:'Noir Banquet Atelier', district:'Yenimahalle', min:25, price:2069, drinks:519, stars:83, votes:17,
    title:['Gala Yemeği','Gala Dinner'], dish:['Karabiberli dana bonfile','Peppercorn beef tenderloin'], type:'cloche' },
  { id:'lunch', brand:'Luna Banquet House', district:'Pursaklar', min:15, price:1189, drinks:339, stars:73, votes:15,
    title:['Kurumsal Öğle Yemeği','Corporate Lunch'], dish:['Izgara tavuk tabağı','Grilled chicken plate'], type:'case' },
  { id:'cocktail', brand:'Etoile Events Catering', district:'Etimesgut', min:20, price:1555, drinks:455, stars:58, votes:12,
    title:['Kokteyl Daveti','Cocktail Reception'], dish:['Mini porsiyon dana burginyon','Mini beef bourguignon cups'], type:'glass' },
  { id:'dinner', brand:'Velvet Fork Catering', district:'Polatlı', min:20, price:1840, drinks:490, stars:97, votes:20,
    title:['Özel Akşam Yemeği','Private Dinner'], dish:['Kırmızı şarap soslu dana yanağı','Red wine beef cheeks'], type:'cloche' }
];
const categories = {all:['Tümü','All'], glass:['Kutlama','Celebration'], cloche:['Akşam yemeği','Dinner'],
  cup:['Brunch','Brunch'], leaf:['Vejetaryen','Vegetarian'], case:['Kurumsal','Corporate']};
const variants = ['sofra','pazar','gece'];
const version = variants.includes(location.hash.slice(1)) ? location.hash.slice(1) : 'sofra';
document.body.className = version;
const editorial = version === 'sofra', market = version === 'pazar';
const features = (editorial ? ['table','wedding','brunch'] : ['dinner','gala','wedding']).map(id => menus.find(m => m.id === id));
const saved = new Set();
const $ = selector => document.querySelector(selector);
const modal = $('dialog');
let language = location.search === '?lang=en' ? 1 : 0;
let feature = 0, category = 'all', query = '', guests = '', sort = 'default';
const t = (tr,en) => language ? en : tr;
const icon = name => `<svg class="icon icon-${name}" aria-hidden="true"><use href="#${name}"></use></svg>`;
const amount = n => `${n.toLocaleString(t('tr-TR','en-GB'))} TL`;
const minimum = m => t(`En az ${m.min} kişi`,`Min. ${m.min} guests`);
const rate = m => `${icon('star')} ${(m.stars / m.votes).toLocaleString(t('tr-TR','en-GB'), {minimumFractionDigits:1, maximumFractionDigits:1})} <span>(${m.votes})</span>`;
const locationLabel = `<span class="city">${icon('pin')} Ankara</span>`;
const savedLabel = () => t('Favorilerim','Saved menus');

function header() {
  return `<a class="skip" href="#catalogue">${t('Menülere geç','Skip to menus')}</a>
    <header><div class="wrap top">
      <a class="brand" href="index.html${t('','?lang=en')}" aria-label="Velsoir Le Goût · ${t('Tasarımlar','Designs')}">Velsoir <em>Le Goût</em></a>
      ${market ? locationLabel : ''}
      <nav><a href="#catalogue">${t('Menüler','Menus')}</a><button data-action="brands">${t('Firmalar','Caterers')}</button>
      <button data-action="help">${t('Nasıl çalışır?','How it works')}</button></nav>
      <div class="actions">${market ? '' : locationLabel}
        <button data-action="lang" aria-label="${t('English','Türkçe')}"><span class="current">${t('TR','EN')}</span> / ${t('EN','TR')}</button>
        <button data-action="saved" aria-label="${savedLabel()}">${icon('heart')}<b hidden></b></button>
      </div>
    </div></header>`;
}

function filters() {
  return `<form role="search">
    <label>${icon('search')}<input type="search" name="q" placeholder="${t('Menü, firma veya ilçe','Menu, caterer or district')}" aria-label="${t('Menü, firma veya ilçe','Menu, caterer or district')}"></label>
    <label>${icon('people')}<input type="number" name="people" inputmode="numeric" min="1" max="10000" placeholder="${t('Kişi sayısı','Guests')}" aria-label="${t('Kişi sayısı','Guests')}"></label>
    <button class="primary">${t('Ara','Search')} ${icon('right')}</button>
  </form>`;
}

function featureContent() {
  const m = features[feature];
  const controls = `<div class="pager"><button data-action="prev" aria-label="${t('Önceki','Previous')}">${icon('right')}</button>
    <button data-action="next" aria-label="${t('Sonraki','Next')}">${icon('right')}</button></div>`;
  return `<img class="cover" src="photos/${m.id}.webp" alt="" fetchpriority="high">
    <div class="feature-info wrap">
      ${editorial ? `<button data-menu="${m.id}"><small>${m.brand}</small>${m.title[language]} ${icon('right')}</button>${controls}` :
      `<div class="feature-copy"><small>${t('Gecenin seçkisi','Tonight’s selection')} &nbsp; / &nbsp; 0${feature + 1}</small>
       <h1>${m.title[language]}</h1><p><span>${m.brand}</span><i>·</i><span>${minimum(m)}</span><i>·</i><span>${amount(m.price)} ${t('/ kişi','/ guest')}</span></p>
       <button class="primary" data-menu="${m.id}">${t('Menüyü incele','View menu')} ${icon('right')}</button></div>
       <div class="reel">${features.map((item,i) => `<button aria-label="${item.title[language]}" aria-pressed="${i===feature}" data-slide="${i}"><img src="photos/${item.id}.webp" alt=""></button>`).join('')}${controls}</div>`}
    </div>`;
}

function intro() {
  if (market) return `<div class="intro"><div class="wrap"><h1>${t('Nasıl bir davet','What are you')} <em>${t('planlıyorsunuz?','planning?')}</em></h1>${filters()}
    <div class="categories">${Object.entries(categories).map(([key,label]) => `<button data-category="${key}" aria-pressed="${category===key}">${icon(key)} ${label[language]}</button>`).join('')}</div></div></div>`;
  if (!editorial) return `<div class="feature" aria-live="polite">${featureContent()}</div>`;
  return `<section class="intro wrap"><div class="lead">
    <small>${t('Ankara’da catering','Catering in Ankara')}</small>
    <h1>${t('Bir sofra,','One table,')}<br><em>${t('binbir lezzet.','many tastes.')}</em></h1>
    <p>${t('Davetiniz için bir menü seçin, porsiyonları misafirlerinizin damak zevkine göre paylaşın.', 'Choose a menu for your event and divide the servings to suit your guests.')}</p>
    ${filters()}</div><div class="feature" aria-live="polite">${featureContent()}</div></section>`;
}

function render() {
  document.documentElement.lang = t('tr','en');
  document.title = `Velsoir Le Goût · ${version[0].toUpperCase()+version.slice(1)}`;
  $('#screen').innerHTML = `${header()}<main>${intro()}
    <section class="wrap" id="catalogue" tabindex="-1">
      <div class="toolbar"><h2>${market ? t('Tüm menüler','All menus') : t('Menüleri keşfedin','Explore menus')}</h2>
        ${!market && !editorial ? filters() : ''}
        <label class="sort">${icon('sort')}<select aria-label="${t('Sıralama','Sort menus')}">
          <option value="default">${t('Önerilen','Featured')}</option><option value="low">${t('En düşük fiyat','Lowest price')}</option>
          <option value="high">${t('En yüksek fiyat','Highest price')}</option><option value="stars">${t('En yüksek puan','Highest rated')}</option>
        </select></label></div>
      <div id="status" role="status"></div><div id="cards"></div>
      <p class="note">${t('Fiyatlar kişi başıdır ve standart içecek paketini içerir. Menü seçimlerinize göre değişebilir. Görseller temsilidir.', 'Per-guest prices include the default drinks package and may vary with your choices. Photos are illustrative.')}</p>
    </section></main>
    <footer class="wrap"><a href="index.html${t('','?lang=en')}">${t('Tasarım seçenekleri','Design options')}</a><span>Velsoir Le Goût · Ankara</span></footer>`;
  $('[name=q]').value = query;
  $('[name=people]').value = guests;
  $('select').value = sort;
  $('form').onsubmit = e => {
    e.preventDefault();
    query = $('[name=q]').value.trim(); guests = $('[name=people]').value;
    results(); focusResults();
  };
  $('select').onchange = e => {sort = e.target.value; results();};
  results();
}

function card(m) {
  return `<article><button class="menu" data-menu="${m.id}">
    <span class="photo"><img src="photos/${m.id}.webp" alt="" loading="lazy"></span>
    <span class="details"><span class="vendor">${m.brand}</span><span class="rating">${rate(m)}</span>
      <strong>${m.title[language]}</strong><span class="terms">${icon('people')} ${minimum(m)}</span>
      <span class="price"><b>${amount(m.price)}</b> ${t('/ kişi','/ guest')}</span></span>
    </button><button class="save" data-save="${m.id}" aria-label="${t('Favori','Save')}: ${m.title[language]}">${icon('heart')}</button></article>`;
}

const fold = text => text.toLocaleLowerCase('tr').replaceAll('ı','i').normalize('NFD').replace(/\p{M}/gu,'');
function results() {
  const list = menus.filter(m => (category === 'all' || category === m.type) && (!guests || guests >= m.min)
    && fold([...m.title,m.brand,m.district].join(' ')).includes(fold(query)));
  if (sort==='low') list.sort((a,b) => a.price-b.price);
  if (sort==='high') list.sort((a,b) => b.price-a.price);
  if (sort==='stars') list.sort((a,b) => b.stars/b.votes-a.stars/a.votes);
  const active = query || guests || category!=='all';
  if (market) $('h2').textContent = active ? t('Arama sonuçları','Results') : t('Tüm menüler','All menus');
  $('#status').innerHTML = `<span class="${active?'':'sr'}">${list.length ? t(`${list.length} menü`,`${list.length} menu${list.length===1?'':'s'}`) : t('Uygun menü bulunamadı.','No matching menus.')}</span>
    ${active ? `<button data-action="clear">${t('Filtreleri temizle','Clear filters')} ${icon('close')}</button>` : ''}`;
  $('#cards').innerHTML = list.map(card).join('');
  updateSaved();
}
function focusResults() {
  $('#catalogue').focus({preventScroll:true});
  $('#catalogue').scrollIntoView({block:'start'});
}
function updateSaved() {
  document.querySelectorAll('[data-save]').forEach(el => el.setAttribute('aria-pressed',saved.has(el.dataset.save)));
  const count = $('[data-action=saved] b');
  count.textContent = saved.size; count.hidden = !saved.size;
  count.parentElement.setAttribute('aria-label',`${savedLabel()} (${saved.size})`);
}

function openPanel(title,content) {
  modal.innerHTML = `<button data-action="close" aria-label="${t('Kapat','Close')}">${icon('close')}</button><h2 id="modal-title">${title}</h2>${content}`;
  if (!modal.open) modal.showModal();
  modal.scrollTop = 0; $('[data-action=close]').focus();
  updateSaved();
}
function showMenu(m) {
  openPanel(m.title[language],`<p>${m.brand} · ${m.district}</p><img src="photos/${m.id}.webp" alt="">
    <p>${minimum(m)} · ${t('Menü puanı','Menu rating')} ${rate(m)}</p>
    <small>${t('Örnek ana yemek','Sample main')}</small><p>${m.dish[language]}</p>
    <dl><dt>${t('Temel menü','Base menu')}</dt><dd>${amount(m.price-m.drinks)}</dd>
    <dt>${t('İçecek paketi','Drinks package')}</dt><dd>${amount(m.drinks)}</dd>
    <dt>${t('Kişi başı','Per guest')}</dt><dd>${amount(m.price)}</dd></dl>
    <button data-save="${m.id}" class="primary">${icon('heart')} ${t('Favori','Favourite')}</button>
    <p class="note">${t('Örnek menü. Görsel temsilidir. Alerjen bilgisi için firmayla görüşün.', 'Sample menu. Illustrative photo. Ask the caterer about allergens.')}</p>`);
}
function slide(n) {
  const previous = document.activeElement.dataset;
  feature = (n+features.length)%features.length;
  $('.feature').innerHTML = featureContent();
  const target = previous.slide != null ? `[data-slide="${feature}"]` : `[data-action="${previous.action}"]`;
  $(target)?.focus({preventScroll:true});
}
const actions = {
  prev: () => slide(feature-1), next: () => slide(feature+1), close: () => modal.close(),
  lang() {language = 1-language; render(); $('[data-action=lang]').focus({preventScroll:true});},
  clear() {category='all'; query=guests=''; render(); focusResults();},
  brands() {openPanel(t('Firmalar','Caterers'),menus.map(m => `<button class="row" data-menu="${m.id}">${m.brand} ${icon('right')}</button>`).join(''));},
  saved() {openPanel(savedLabel(),saved.size ? menus.filter(m => saved.has(m.id)).map(m => `<button class="row" data-menu="${m.id}">${m.title[language]} <b>${amount(m.price)}</b></button>`).join('') :
    `<p>${t('Bir menüyü buraya eklemek için kalbe dokunun.','Tap the heart on a menu to save it here.')}</p>`);},
  help() {openPanel(t('Nasıl çalışır?','How it works'),`<p>${t('Menüleri kişi sayısına göre süzün. Kalbe dokunarak beğendiklerinizi bu sayfada karşılaştırın.', 'Filter menus by guest count. Select the heart to compare favourites on this page.')}</p><p>${t('Bu bir tasarım önizlemesidir. Sipariş ve tarih kontrolü uygulamada yapılır.', 'This is a design preview. Booking and date checks happen in the app.')}</p>`);}
};
document.addEventListener('click', e => {
  if (e.target.closest('a[href="#catalogue"]')) {
    e.preventDefault();
    focusResults();
    return;
  }
  const el = e.target.closest('button');
  if (!el) return;
  const {action,menu,save,slide:index,category:key} = el.dataset;
  if (action) actions[action]();
  if (menu) showMenu(menus.find(m => m.id === menu));
  if (save) {if (saved.has(save)) saved.delete(save); else saved.add(save); updateSaved();}
  if (index != null) slide(+index);
  if (key) {
    category = key;
    document.querySelectorAll('[data-category]').forEach(b => b.setAttribute('aria-pressed',b===el));
    results();
  }
});
render();
