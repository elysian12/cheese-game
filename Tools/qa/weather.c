// Bad weather for one test copy: really delays, drops or blocks the UDP packets of the process it is loaded into (macOS, DYLD_INSERT_LIBRARIES).
// clang -dynamiclib -O2 -o weather.dylib weather.c      WEATHER=<file>, one line, read five times a second:  <delay ms> <jitter ms> <loss %> <cut 0|1>
// Half of the delay is put on every outgoing packet and half on every incoming one, so the round trip grows by exactly that much. Loss works in both directions, each on its own. Cut: nothing in, nothing out, no new connections.
#include <sys/socket.h>
#include <netinet/in.h>
#include <arpa/inet.h>
#include <netdb.h>
#include <errno.h>
#include <fcntl.h>
#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#include <time.h>
#include <poll.h>
#include <sys/select.h>
static volatile double delay, jitter, loss; static volatile int cut; static volatile long sent, dropped, got, lost;
typedef struct P { struct P *next; double due; int fd, flags; socklen_t al; struct sockaddr_storage a; size_t n; char d[]; } P;
static P *head; static pthread_mutex_t m = PTHREAD_MUTEX_INITIALIZER; static pthread_once_t once = PTHREAD_ONCE_INIT;
static P *in; static int ours[64], ourn;                 // packets that have arrived but may not be seen yet; the sockets this is done for
static double now(void) { return clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1e6; } static double r01(void) { return arc4random() / 4294967296.0; }
static void put(P **q, P *p) { pthread_mutex_lock(&m); while (*q && (*q)->due <= p->due) q = &(*q)->next; p->next = *q; *q = p; pthread_mutex_unlock(&m); }
static void *work(void *x) { double read = 0, said = 0; const char *f = getenv("WEATHER"), *l = getenv("WEATHER_LOG");
  for (;;) { double t = now(); if (t - read > 200) { read = t; FILE *q = f ? fopen(f, "r") : 0; double a, b, c; int k; if (q) { if (fscanf(q, "%lf %lf %lf %d", &a, &b, &c, &k) == 4) { delay = a; jitter = b; loss = c / 100; cut = k; } fclose(q); } }
    if (l && t - said > 1000) { said = t; FILE *q = fopen(l, "w"); if (q) { fprintf(q, "sent %ld dropped %ld received %ld lost %ld\n", sent, dropped, got, lost); fclose(q); } }
    for (;;) { pthread_mutex_lock(&m); P *p = head; if (p && p->due <= t) head = p->next; else p = 0; pthread_mutex_unlock(&m); if (!p) break; if (!cut) sendto(p->fd, p->d, p->n, p->flags, p->al ? (struct sockaddr *)&p->a : 0, p->al); free(p); }
    for (int i = 0; i < ourn; i++) for (;;) { char d[2048]; struct sockaddr_storage a; socklen_t al = sizeof a; int fd = ours[i]; if (fd < 0) break; ssize_t k = recvfrom(fd, d, sizeof d, MSG_DONTWAIT, (struct sockaddr *)&a, &al); if (k < 0) { if (errno == EBADF || errno == ENOTSOCK) ours[i] = -1; break; }
      got++; if (cut || r01() < loss) { lost++; continue; } P *p = malloc(sizeof *p + k); double w = delay / 2 + (r01() * 2 - 1) * jitter / 2; p->due = now() + (w > 0 ? w : 0); p->fd = fd; p->al = al; p->a = a; p->n = k; memcpy(p->d, d, k); put(&in, p); }
    usleep(500); } return 0; }
static void go(void) { pthread_t t; pthread_create(&t, 0, work, 0); }
__attribute__((constructor)) static void start(void) { if (getenv("WEATHER")) pthread_once(&once, go); }
static int udp(int fd, const struct sockaddr *a) { int t = 0; socklen_t n = sizeof t; if (getsockopt(fd, SOL_SOCKET, SO_TYPE, &t, &n) || t != SOCK_DGRAM) return 0; struct sockaddr_storage s; if (!a) { n = sizeof s; if (getpeername(fd, (struct sockaddr *)&s, &n)) return 0; a = (void *)&s; } int p = a->sa_family == AF_INET ? ntohs(((struct sockaddr_in *)a)->sin_port) : a->sa_family == AF_INET6 ? ntohs(((struct sockaddr_in6 *)a)->sin6_port) : 53; return p != 53; }
static int mine(int fd) { for (int i = 0; i < ourn; i++) if (ours[i] == fd) return 1; return 0; }
static void adopt(int fd) { pthread_mutex_lock(&m); if (!mine(fd)) { int i = 0; while (i < ourn && ours[i] >= 0) i++; if (i < 64) { ours[i] = fd; if (i == ourn) ourn++; } } pthread_mutex_unlock(&m); }
static ssize_t out(int fd, const void *d, size_t n, int fl, const struct sockaddr *a, socklen_t al) {
  if (!getenv("WEATHER") || !udp(fd, a)) return sendto(fd, d, n, fl, a, al); adopt(fd); sent++; if (cut || r01() < loss) { dropped++; return n; } double w = delay / 2 + (r01() * 2 - 1) * jitter / 2; if (w < .5) return sendto(fd, d, n, fl, a, al);
  P *p = malloc(sizeof *p + n); p->due = now() + w; p->fd = fd; p->flags = fl; p->al = a ? al : 0; if (a) memcpy(&p->a, a, al); p->n = n; memcpy(p->d, d, n); put(&head, p); return n; }
static ssize_t w_sendto(int fd, const void *d, size_t n, int fl, const struct sockaddr *a, socklen_t al) { return out(fd, d, n, fl, a, al); }
static ssize_t w_send(int fd, const void *d, size_t n, int fl) { return out(fd, d, n, fl, 0, 0); }
static ssize_t w_sendmsg(int fd, const struct msghdr *h, int fl) { if (h->msg_iovlen != 1 || h->msg_controllen) return sendmsg(fd, h, fl); return out(fd, h->msg_iov[0].iov_base, h->msg_iov[0].iov_len, fl, h->msg_name, h->msg_namelen); }
static int waits(int fd, int fl) { return !(fl & MSG_DONTWAIT) && !(fcntl(fd, F_GETFL) & O_NONBLOCK); }
static int due(int fd) { double t = now(); int y = 0; pthread_mutex_lock(&m); for (P *p = in; p && p->due <= t; p = p->next) if (p->fd == fd) { y = 1; break; } pthread_mutex_unlock(&m); return y; }
static ssize_t w_recvfrom(int fd, void *d, size_t n, int fl, struct sockaddr *a, socklen_t *al) {
  if (!mine(fd)) return recvfrom(fd, d, n, fl, a, al);
  for (;;) { double t = now(); pthread_mutex_lock(&m); P **q = &in; while (*q && (*q)->fd != fd) q = &(*q)->next; P *p = *q; if (p && p->due > t) p = 0; if (p && !(fl & MSG_PEEK)) *q = p->next; size_t k = 0; if (p) { k = p->n < n ? p->n : n; memcpy(d, p->d, k); if (a && al) { socklen_t c = p->al < *al ? p->al : *al; memcpy(a, &p->a, c); *al = p->al; } } pthread_mutex_unlock(&m);
    if (p) { if (!(fl & MSG_PEEK)) free(p); return k; } if (!waits(fd, fl)) { errno = EAGAIN; return -1; } usleep(500); } }
static ssize_t w_recv(int fd, void *d, size_t n, int fl) { return w_recvfrom(fd, d, n, fl, 0, 0); }
static ssize_t w_recvmsg(int fd, struct msghdr *h, int fl) { if (!mine(fd) || h->msg_iovlen != 1) return recvmsg(fd, h, fl); socklen_t al = h->msg_namelen; ssize_t k = w_recvfrom(fd, h->msg_iov[0].iov_base, h->msg_iov[0].iov_len, fl, h->msg_name, h->msg_name ? &al : 0); if (k >= 0) { if (h->msg_name) h->msg_namelen = al; h->msg_controllen = 0; h->msg_flags = 0; } return k; }
static int w_poll(struct pollfd *f, nfds_t n, int ms) { int any = 0; for (nfds_t i = 0; i < n; i++) any |= f[i].fd >= 0 && (f[i].events & POLLIN) && mine(f[i].fd); if (!any) return poll(f, n, ms); double end = now() + ms;
  for (;;) { struct pollfd g[n]; memcpy(g, f, sizeof g); int y[n]; for (nfds_t i = 0; i < n; i++) { y[i] = g[i].fd >= 0 && (g[i].events & POLLIN) && mine(g[i].fd); if (y[i]) g[i].events &= ~POLLIN; } int r = poll(g, n, 0); if (r < 0) return r; r = 0; for (nfds_t i = 0; i < n; i++) { f[i].revents = g[i].revents | (y[i] && due(f[i].fd) ? POLLIN : 0); r += f[i].revents != 0; } if (r || (ms >= 0 && now() >= end)) return r; usleep(500); } }
static int w_select(int n, fd_set *r, fd_set *w, fd_set *e, struct timeval *t) { int any = 0; if (r) for (int i = 0; i < n; i++) any |= FD_ISSET(i, r) && mine(i); if (!any) return select(n, r, w, e, t); double end = t ? now() + t->tv_sec * 1e3 + t->tv_usec / 1e3 : 1e18; fd_set R = *r, W, E; if (w) W = *w; if (e) E = *e;
  for (;;) { fd_set a = R; for (int i = 0; i < n; i++) if (mine(i)) FD_CLR(i, &a); if (w) *w = W; if (e) *e = E; struct timeval z = {0, 0}; int k = select(n, &a, w, e, &z); if (k < 0) return k; for (int i = 0; i < n; i++) if (FD_ISSET(i, &R) && mine(i) && due(i)) { FD_SET(i, &a); k++; } if (k || now() >= end) { *r = a; return k; } usleep(500); } }
static int w_connect(int fd, const struct sockaddr *a, socklen_t n) { if (cut && a->sa_family != AF_UNIX) { errno = ENETUNREACH; return -1; } return connect(fd, a, n); }
static int w_getaddrinfo(const char *h, const char *s, const struct addrinfo *i, struct addrinfo **r) { return cut ? EAI_NONAME : getaddrinfo(h, s, i, r); }
#define SWAP(f) __attribute__((used, section("__DATA,__interpose"))) static struct { const void *n, *o; } i_##f = { (const void *)w_##f, (const void *)f };
SWAP(sendto) SWAP(send) SWAP(sendmsg) SWAP(recvfrom) SWAP(recv) SWAP(recvmsg) SWAP(poll) SWAP(select) SWAP(connect) SWAP(getaddrinfo)
