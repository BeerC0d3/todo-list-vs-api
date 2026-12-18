import { createApp } from 'vue';
import { createPinia } from 'pinia';
import { Quasar, Notify, Dialog, Loading } from 'quasar';
import quasarLangEs from 'quasar/lang/es';

// Estilos e iconos oficiales de Quasar
import '@quasar/extras/material-icons/material-icons.css';
import 'quasar/src/css/index.sass';
import './css/app.scss';

import App from './App.vue';
import { router } from './router';

const app = createApp(App);

app.use(createPinia());
app.use(router);
app.use(Quasar, {
  lang: quasarLangEs,
  plugins: {
    Notify,
    Dialog,
    Loading,
  },
  config: {
    notify: {
      position: 'top-right',
      timeout: 3200,
    },
  },
});

app.mount('#app');
