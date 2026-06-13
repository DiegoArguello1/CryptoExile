import { reactive } from 'vue';

const savedUser = localStorage.getItem('loggedInUser');

export const store = reactive({
  loggedInUser: savedUser ? JSON.parse(savedUser) : null,
  setLoggedInUser(user) {
    this.loggedInUser = user;
    if (user) {
      localStorage.setItem('loggedInUser', JSON.stringify(user));
    } else {
      localStorage.removeItem('loggedInUser');
    }
  }
});
