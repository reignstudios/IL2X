struct S { int a; int b; };
void g(void) { struct S volatile s = {0}; (void)s; }
