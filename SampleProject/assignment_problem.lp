%% Improved formalization due to Adam Smith of MSR (formerly of UC Santa Cruz).
utility(S,C, 5*FB+4*SB ) :- student_bid(C,S,SB); SB > 0; faculty_bid(C,S,FB); FB > 0 ; available(S).
utility(S,bench,0) :- student(S).
N { assigned(S,C) : utility(S,C,U) } N :- tas_required(C,N).
1 { assigned(S,C) : utility(S,C,U) } 1 :- student(S).
#maximize { U,S : assigned(S,C), utility(S,C,U) }.

available(S) :- student(S), not reject(S), not preallocated(S).

:- % profitable swap (students should swap courses if it increases score)
  assigned(S1,C1);
  assigned(S2,C2);
  S1 < S2;
  utility(S1,C1,U1);
  utility(S2,C2,U2);
  utility(S1,C2,U1Swap);
  utility(S2,C1,U2Swap);
  U1 + U2 < U1Swap + U2Swap.
  
:- % canonical swap (student should swap courses if it preserves score and sorts the courses)
  assigned(S1,C1);
  assigned(S2,C2);
  S1 < S2;
  utility(S1,C1,U1);
  utility(S2,C2,U2);
  utility(S1,C2,U1Swap);
  utility(S2,C1,U2Swap);
  C1 < C2;
  U1 + U2 == U1Swap + U2Swap. 

% Pick the assignment that maximizes utility.
%#maximize { FB+SB, S, C : assigned(S, C), faculty_bid(C, S, FB), student_bid(C, S, SB) }.

successful_bid(S, E, C, SB, FB) :-
   assigned(S, C),
   email(S, E),
   student_bid(C, S, SB),
   faculty_bid(C, S, FB).

unsuccessful(S, E) :-
   email(S,E),
   not preallocated(S),
   assigned(S, bench).

#show successful_bid/5.
#show unsuccessful/2.
