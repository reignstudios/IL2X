void f(int *p);
void g(void) { int volatile v = 0; f(&v); }
