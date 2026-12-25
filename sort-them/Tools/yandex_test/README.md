# Локальный тест сборки для Яндекса

`Tools/yandex_test/run.sh Builds/WebGL_17_yandex.zip [порт]` распаковывает архив во временную папку, добавляет CSP из черновика 598020 (снят 25.12.2026) и подставной SDK Яндекса, затем запускает локальный сервер. Остановка: Ctrl+C. Для каждой новой сборки брать новый порт, иначе браузер отдаёт старые файлы из кэша.

Без `owned=1` покупки нет, с `owned=1` покупка `no_ads_discount` уже сделана.

Что смотреть в консоли страницы:
- `__alerts.length`: окна ошибок Unity, должно быть 0;
- `__calls`: вызовы SDK (`ready`, `getEntries carsSorted`, при `owned=1` ещё `hideBannerAdv`);
- `__media`: запуски `<audio>`, должно быть 0; `__buf`: музыка через Web Audio;
- `__warn`: предупреждения, в том числе `Yandex SDK request failed`.

Подставной SDK отвечает на лидерборд `carsSorted`, на любое другое имя даёт ошибку, как настоящий.

## Сброс тестовой покупки на черновике

Кнопки в консоли Яндекса нет. Тестовые логины: «Инап-покупки» → «Настройки» → «Тестовые пользователи». Команда ниже удаляет покупку навсегда. В DevTools на странице черновика выбрать контекст `app-598020.games.s3.yandex.net`, выполнить, обновить страницу:

```js
(async () => {
  const p = bridge.platform.sdk.payments;
  const list = (await p.getPurchases()).filter(x => x.productID === 'no_ads_discount');
  for (const x of list) await p.consumePurchase(x.purchaseToken);
  console.log('Удалено покупок: ' + list.length);
})();
```
