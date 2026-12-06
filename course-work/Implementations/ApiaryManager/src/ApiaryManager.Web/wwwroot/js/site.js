// Брояч на символи за всички текстови полета с maxlength – показва колко символа остават.
document.addEventListener('DOMContentLoaded', () => {
  // Ограниченията от модела ([StringLength]) се прилагат и като HTML maxlength.
  document.querySelectorAll('[data-val-length-max]').forEach(el => {
    if (!el.hasAttribute('maxlength')) el.setAttribute('maxlength', el.dataset.valLengthMax);
  });

  document.querySelectorAll('form[method="post"] input[maxlength]:not([type=hidden]), form[method="post"] textarea[maxlength]').forEach(el => {
    const max = parseInt(el.getAttribute('maxlength'), 10);
    if (!max || max > 2000) return;
    const counter = document.createElement('div');
    counter.className = 'char-counter';
    const update = () => { counter.textContent = `${el.value.length} / ${max}`; };
    el.insertAdjacentElement('afterend', counter);
    el.addEventListener('input', update);
    update();
  });

  // Преглед на избраната снимка преди качване
  const photoInput = document.getElementById('photo');
  const preview = document.getElementById('photo-preview');
  if (photoInput && preview) {
    photoInput.addEventListener('change', () => {
      const file = photoInput.files && photoInput.files[0];
      if (!file) return;
      preview.src = URL.createObjectURL(file);
      preview.classList.remove('d-none');
    });
  }
});
