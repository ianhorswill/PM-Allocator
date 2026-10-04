using System;
using System.Collections.Generic;
using System.Text;

namespace PM_Allocator.Allocator
{
    public class Term
    {
        public readonly string Functor;
        public readonly string[] Arguments;

        public Term(string functor, string[] arguments)
        {
            Functor = functor;
            Arguments = arguments;
        }
    }
}
