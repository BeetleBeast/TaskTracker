import { mount } from 'svelte'
import './app.css'
import App from './App.svelte'
// Sets a chosen theme before the app is drawn.
import './state/theme.svelte'

const app = mount(App, {
  target: document.getElementById('app')!,
})

export default app
